namespace Herald.Function;

public sealed class EntraOptions
{
    /// <summary>Base address of the external tenant, e.g. https://scaurz.ciamlogin.com.</summary>
    public string Instance { get; set; } = "";

    public string TenantId { get; set; } = "";

    /// <summary>
    /// Client ID of the custom authentication extension's app registration, which every token must be issued for.
    /// </summary>
    public string ExtensionClientId { get; set; } = "";

    public string MetadataAddress => $"{Instance.TrimEnd('/')}/{TenantId}/v2.0/.well-known/openid-configuration";
}
