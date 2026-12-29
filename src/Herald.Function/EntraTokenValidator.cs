using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Herald.Function;

/// <summary>
/// Checks that a request really comes from Entra's custom authentication extensions service. The endpoint is public, so
/// this is its only protection.
/// </summary>
public sealed class EntraTokenValidator
{
    /// <summary>Microsoft's service that calls custom authentication extensions. The same in every tenant.</summary>
    private const string ExtensionsServiceAppId = "99045fe1-7639-4a75-9d4a-577b6ca3810f";

    private const int MaxLoggedClaimLength = 200;

    private readonly JsonWebTokenHandler _tokenHandler = new();
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configurationManager;
    private readonly TokenValidationParameters _validationParameters;

    public EntraTokenValidator(
        ConfigurationManager<OpenIdConnectConfiguration> configurationManager,
        IOptions<EntraOptions> options)
    {
        _configurationManager = configurationManager;

        // The issuer and signing keys come from the tenant's discovery document, through the configuration manager.
        _validationParameters = new TokenValidationParameters
        {
            ConfigurationManager = configurationManager,
            ValidAudience = options.Value.ExtensionClientId
        };
    }

    /// <summary>
    /// Takes no cancellation token on purpose. When Entra gives up on a slow call, finishing it still caches the signing
    /// keys for the next one and still logs how long it took.
    /// </summary>
    public async Task<TokenCheckResult> ValidateAsync(string? authorizationHeader)
    {
        if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out var header)
            || !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(header.Parameter))
        {
            return new TokenCheckResult("no bearer token");
        }

        string? version, issuer, audience, caller;
        try
        {
            var token = _tokenHandler.ReadJsonWebToken(header.Parameter);
            version = ReadClaim(token, "ver");
            issuer = token.Issuer;
            audience = string.Join(' ', token.Audiences);
            caller = ReadClaim(token, version == "1.0" ? "appid" : "azp");
        }
        catch (Exception ex) when (ex is ArgumentException or SecurityTokenException)
        {
            return new TokenCheckResult("unreadable token");
        }

        var failedCheck = await FindFailedCheckAsync(header.Parameter, caller);

        return new TokenCheckResult(failedCheck, ForLog(version), ForLog(issuer), ForLog(audience), ForLog(caller));
    }

    private async Task<string?> FindFailedCheckAsync(string token, string? caller)
    {
        try
        {
            // Cached after the first call. Without this, failing to load the keys would look like a bad signature.
            await _configurationManager.GetConfigurationAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            return "signing keys unavailable";
        }

        var result = await _tokenHandler.ValidateTokenAsync(token, _validationParameters);
        if (!result.IsValid)
        {
            return result.Exception switch
            {
                SecurityTokenInvalidSignatureException => "signature",
                SecurityTokenExpiredException or SecurityTokenNotYetValidException
                    or SecurityTokenNoExpirationException or SecurityTokenInvalidLifetimeException => "lifetime",
                SecurityTokenInvalidAudienceException => "aud",
                SecurityTokenInvalidIssuerException => "iss",
                // Only the type: the message can contain parts of the token.
                var other => other?.GetType().Name ?? "unknown"
            };
        }

        return string.Equals(caller, ExtensionsServiceAppId, StringComparison.OrdinalIgnoreCase) ? null : "azp/appid";
    }

    private static string? ReadClaim(JsonWebToken token, string name) =>
        token.TryGetPayloadValue<string>(name, out var value) ? value : null;

    /// <summary>A rejected token's claims can be anything a caller chose, so keep them short and on one line.</summary>
    private static string? ForLog(string? claim)
    {
        if (claim is null) return null;

        var shortened = claim.Length > MaxLoggedClaimLength ? claim[..MaxLoggedClaimLength] : claim;
        return string.Concat(shortened.Select(c => char.IsControl(c) ? ' ' : c));
    }
}

/// <param name="FailedCheck">The first check that failed, or null if the token is valid.</param>
/// <param name="Caller">The azp claim of a v2 token, or the appid claim of a v1 token.</param>
public sealed record TokenCheckResult(
    string? FailedCheck,
    string? Version = null,
    string? Issuer = null,
    string? Audience = null,
    string? Caller = null)
{
    public bool IsValid => FailedCheck is null;
}
