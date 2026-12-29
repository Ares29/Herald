namespace Herald.Function;

public sealed class ZeptoMailOptions
{
    public const string TokenScheme = "Zoho-enczapikey";

    /// <summary>Depends on the account's region. A token only works in its own region.</summary>
    public string BaseUrl { get; set; } = "";

    /// <summary>The Send Mail Token as copied from Zoho, with or without the scheme in front.</summary>
    public string Token { get; set; } = "";

    /// <summary>The token without the scheme.</summary>
    public string TokenValue
    {
        get
        {
            var token = Token.Trim();
            return token.StartsWith(TokenScheme, StringComparison.OrdinalIgnoreCase) ? token[TokenScheme.Length..].Trim() : token;
        }
    }
}
