using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Herald.Tests.Integration.Fixture;

/// <summary>Signs tokens the way Entra does, with a key of the tests' own.</summary>
public sealed class EntraTokens : IDisposable
{
    public const string TenantId = "11111111-1111-1111-1111-111111111111";
    public const string ExtensionClientId = "22222222-2222-2222-2222-222222222222";
    public const string Issuer = $"https://{TenantId}.ciamlogin.com/{TenantId}/v2.0";

    /// <summary>Microsoft's service that calls custom authentication extensions.</summary>
    public const string ExtensionsServiceAppId = "99045fe1-7639-4a75-9d4a-577b6ca3810f";

    private const string KeyId = "test-key";

    private readonly RSA _publishedKey = RSA.Create(2048);
    private readonly RSA _unknownKey = RSA.Create(2048);

    /// <summary>The published key, in the format of Entra's key endpoint.</summary>
    public string KeySetJson
    {
        get
        {
            var key = _publishedKey.ExportParameters(includePrivateParameters: false);
            return JsonSerializer.Serialize(new
            {
                keys = new[]
                {
                    new
                    {
                        kty = "RSA",
                        use = "sig",
                        kid = KeyId,
                        n = Base64UrlEncoder.Encode(key.Modulus),
                        e = Base64UrlEncoder.Encode(key.Exponent)
                    }
                }
            });
        }
    }

    /// <summary>Returns a valid token, except for whatever the caller changes.</summary>
    public string Create(
        string issuer = Issuer,
        string audience = ExtensionClientId,
        string caller = ExtensionsServiceAppId,
        string version = "2.0",
        bool expired = false,
        bool signedByUnknownKey = false)
    {
        // Well past the few minutes of clock difference that validation allows.
        var issuedAt = expired ? DateTime.UtcNow.AddHours(-2) : DateTime.UtcNow.AddMinutes(-1);

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = issuedAt.AddHours(1),
            Claims = new Dictionary<string, object>
            {
                ["ver"] = version,
                [version == "1.0" ? "appid" : "azp"] = caller
            },
            SigningCredentials = new SigningCredentials(
                new RsaSecurityKey(signedByUnknownKey ? _unknownKey : _publishedKey) { KeyId = KeyId },
                SecurityAlgorithms.RsaSha256)
        });
    }

    public void Dispose()
    {
        _publishedKey.Dispose();
        _unknownKey.Dispose();
    }
}
