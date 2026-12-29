using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Herald.Tests.Integration.Fixture;

/// <summary>A real HTTP server standing in for both Entra's discovery and key endpoints and ZeptoMail.</summary>
public sealed class FakeServer : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentQueue<ReceivedEmail> _emails = new();

    public string Url => _app.Urls.Single();

    /// <summary>What ZeptoMail was asked to send, whatever it answered.</summary>
    public IReadOnlyCollection<ReceivedEmail> Emails => _emails;

    public bool EntraIsDown { get; set; }

    public int ZeptoMailStatus { get; set; } = StatusCodes.Status201Created;

    public string ZeptoMailResponse { get; set; } = """{"data":[{"code":"EM_104","message":"OK"}],"message":"OK"}""";

    public TimeSpan ZeptoMailDelay { get; set; } = TimeSpan.Zero;

    public FakeServer(EntraTokens tokens)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();

        _app.MapGet($"/{EntraTokens.TenantId}/v2.0/.well-known/openid-configuration", () => EntraIsDown
            ? Results.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : Results.Json(new { issuer = EntraTokens.Issuer, jwks_uri = $"{Url}/keys" }));
        _app.MapGet("/keys", () => Results.Text(tokens.KeySetJson, "application/json"));

        _app.MapPost("/v1.1/email", async (HttpContext context) =>
        {
            using var body = await JsonDocument.ParseAsync(context.Request.Body);
            _emails.Enqueue(new ReceivedEmail(context.Request.Headers.Authorization.ToString(), body.RootElement.Clone()));

            await Task.Delay(ZeptoMailDelay, context.RequestAborted);
            return Results.Text(ZeptoMailResponse, "application/json", statusCode: ZeptoMailStatus);
        });
    }

    public Task StartAsync() => _app.StartAsync();

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}

public sealed record ReceivedEmail(string Authorization, JsonElement Body);
