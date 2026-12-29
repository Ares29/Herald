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

        // One for the whole app, because it caches the signing keys.
        builder.Services.AddSingleton(sp => new ConfigurationManager<OpenIdConnectConfiguration>(
            sp.GetRequiredService<IOptions<EntraOptions>>().Value.MetadataAddress,
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever(sp.GetRequiredService<IHttpClientFactory>().CreateClient(MetadataHttpClient))));

        builder.Services.AddSingleton<EntraTokenValidator>();
    }
}
