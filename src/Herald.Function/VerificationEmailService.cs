using Microsoft.Extensions.Options;

namespace Herald.Function;

public sealed class VerificationEmailService
{
    private const string Subject = "Your Scaurz verification code";

    private readonly VerificationEmailRenderer _renderer;
    private readonly IEmailSender _emailSender;
    private readonly EmailOptions _options;

    public VerificationEmailService(VerificationEmailRenderer renderer, IEmailSender emailSender, IOptions<EmailOptions> options)
    {
        _renderer = renderer;
        _emailSender = emailSender;
        _options = options.Value;
    }

    public Task<EmailSendResult> SendAsync(string toAddress, string code, CancellationToken cancellationToken) =>
        _emailSender.SendAsync(
            new Email
            {
                FromAddress = _options.FromAddress,
                FromName = _options.FromName,
                ToAddress = toAddress,
                Subject = Subject,
                HtmlBody = _renderer.Render(code, _options.LogoUrl)
            },
            cancellationToken);
}
