using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Herald.Function;

public static class HostApplicationBuilderExtensions
{
    private const string MetadataHttpClient = "EntraMetadata";

    public static void ConfigureServices(this IHostApplicationBuilder builder)
    {
        AddEntraTokenValidation(builder);
        AddEmailSending(builder);
    }

    private static void AddEntraTokenValidation(IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<EntraOptions>()
            .Bind(builder.Configuration.GetSection("Entra"))
            .Validate(o => Uri.TryCreate(o.Instance, UriKind.Absolute, out _), "Entra:Instance must be an absolute URL.")
            .Validate(o => Guid.TryParse(o.TenantId, out _), "Entra:TenantId must be a GUID.")
            .Validate(o => Guid.TryParse(o.ExtensionClientId, out _), "Entra:ExtensionClientId must be a GUID.")
            .ValidateOnStart();

        builder.Services.AddHttpClient(MetadataHttpClient, client => client.Timeout = TimeSpan.FromSeconds(5));

        var requireHttps = !builder.Environment.IsDevelopment();

        // One for the whole app, because it caches the signing keys.
        builder.Services.AddSingleton(sp => new ConfigurationManager<OpenIdConnectConfiguration>(
            sp.GetRequiredService<IOptions<EntraOptions>>().Value.MetadataAddress,
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever(sp.GetRequiredService<IHttpClientFactory>().CreateClient(MetadataHttpClient))
            {
                RequireHttps = requireHttps
            }));

        builder.Services.AddSingleton<EntraTokenValidator>();
    }

    private static void AddEmailSending(IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<EmailOptions>()
            .Bind(builder.Configuration.GetSection("Email"))
            .Validate(o => !string.IsNullOrWhiteSpace(o.FromAddress), "Email:FromAddress is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.FromName), "Email:FromName is required.")
            .Validate(o => Uri.TryCreate(o.LogoUrl, UriKind.Absolute, out _), "Email:LogoUrl must be an absolute URL.")
            .ValidateOnStart();

        builder.Services.AddOptions<ZeptoMailOptions>()
            .Bind(builder.Configuration.GetSection("ZeptoMail"))
            .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _), "ZeptoMail:BaseUrl must be an absolute URL.")
            .Validate(o => o.TokenValue.Length > 0, "ZeptoMail:Token is required.")
            .ValidateOnStart();

        // Created here rather than on first use, so that a broken template stops the app from starting.
        builder.Services.AddSingleton(new VerificationEmailRenderer());
        builder.Services.AddTransient<VerificationEmailService>();

        // Without the default loggers, which can include headers: the token must never be logged.
        builder.Services.AddHttpClient<IEmailSender, ZeptoMailSender>().RemoveAllLoggers();
    }
}
