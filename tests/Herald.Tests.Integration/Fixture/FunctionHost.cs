using System.Text;
using Herald.Function;
using Herald.Function.Functions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Herald.Tests.Integration.Fixture;

/// <summary>
/// Runs Herald's real services and passes HTTP requests straight to its functions. The Azure Functions host, which would
/// normally do that, isn't available in a test, so routes and HTTP methods aren't covered.
/// </summary>
public sealed class FunctionHost : IAsyncDisposable
{
    private readonly IHost _host;

    /// <summary>What ASP.NET Core needs to turn a function's result into an HTTP response, as the worker does.</summary>
    private readonly ServiceProvider _resultServices;

    public LogRecorder Logs { get; } = new();

    public FunctionHost(string fakeServerUrl, string zeptoMailToken)
    {
        // Development, because the fake server has no HTTPS.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Development" });

        builder.Configuration["Entra:Instance"] = fakeServerUrl;
        builder.Configuration["Entra:TenantId"] = EntraTokens.TenantId;
        builder.Configuration["Entra:ExtensionClientId"] = EntraTokens.ExtensionClientId;
        builder.Configuration["Email:FromAddress"] = "no-reply@scaurz.test";
        builder.Configuration["Email:FromName"] = "Scaurz";
        builder.Configuration["Email:LogoUrl"] = "https://scaurz.test/logo.png";
        builder.Configuration["ZeptoMail:BaseUrl"] = fakeServerUrl;
        builder.Configuration["ZeptoMail:Token"] = zeptoMailToken;

        // Everything, so the tests also catch a secret in a log line that production would filter out.
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(Logs);
        builder.Logging.SetMinimumLevel(LogLevel.Trace);

        builder.ConfigureServices();
        _host = builder.Build();

        var resultServices = new ServiceCollection();
        resultServices.AddLogging();
        resultServices.AddMvcCore();
        _resultServices = resultServices.BuildServiceProvider();
    }

    public Task StartAsync() => _host.StartAsync();

    public Task<FunctionResponse> PostEmailOtpSendAsync(string body, string? authorization) =>
        RunAsync<EmailOtpSendFunction>(
            "POST", body, authorization, (function, request) => function.RunAsync(request));

    public Task<FunctionResponse> GetHealthReadyAsync() =>
        RunAsync<HealthFunction>("GET", "", null, (function, request) => function.ReadyAsync(request));

    public Task<FunctionResponse> GetHealthLiveAsync() =>
        RunAsync<HealthFunction>("GET", "", null, (function, request) => Task.FromResult(function.Live(request)));

    private async Task<FunctionResponse> RunAsync<TFunction>(
        string method, string body, string? authorization, Func<TFunction, HttpRequest, Task<IActionResult>> run)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = _resultServices };
        context.Request.Method = method;
        context.Request.ContentType = "application/json";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        if (authorization is not null) context.Request.Headers.Authorization = authorization;

        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var function = ActivatorUtilities.CreateInstance<TFunction>(scope.ServiceProvider);
        var result = await run(function, context.Request);
        await result.ExecuteResultAsync(new ActionContext(context, new RouteData(), new ActionDescriptor()));

        return new FunctionResponse(context.Response.StatusCode, Encoding.UTF8.GetString(responseBody.ToArray()));
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
        await _resultServices.DisposeAsync();
    }
}

public sealed record FunctionResponse(int Status, string Body);
