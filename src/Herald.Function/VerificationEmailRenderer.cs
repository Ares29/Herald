using System.Net;

namespace Herald.Function;

/// <summary>Fills in the verification email's template, which is loaded once.</summary>
public sealed class VerificationEmailRenderer
{
    private const string TemplateName = "Herald.Function.Templates.VerificationEmail.html";
    private const string CodePlaceholder = "{{CODE}}";
    private const string LogoUrlPlaceholder = "{{LOGO_URL}}";

    private readonly string _template;

    public VerificationEmailRenderer()
    {
        using var stream = typeof(VerificationEmailRenderer).Assembly.GetManifestResourceStream(TemplateName)
            ?? throw new InvalidOperationException($"The embedded template {TemplateName} is missing.");
        using var reader = new StreamReader(stream);
        _template = reader.ReadToEnd();

        foreach (var placeholder in new[] { CodePlaceholder, LogoUrlPlaceholder })
        {
            if (!_template.Contains(placeholder))
                throw new InvalidOperationException($"The verification email template has no {placeholder} placeholder.");
        }
    }

    public string Render(string code, string logoUrl) => _template
        .Replace(LogoUrlPlaceholder, WebUtility.HtmlEncode(logoUrl))
        .Replace(CodePlaceholder, WebUtility.HtmlEncode(code));
}
