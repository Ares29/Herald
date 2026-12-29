namespace Herald.Function;

public sealed class EmailOptions
{
    public string FromAddress { get; set; } = "";

    public string FromName { get; set; } = "";

    /// <summary>Public address of the logo. Emails already sent keep loading it, so it must never stop working.</summary>
    public string LogoUrl { get; set; } = "";
}
