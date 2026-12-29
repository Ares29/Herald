using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Herald.Function;

/// <summary>Sends an email through Zoho ZeptoMail. The only code that knows about Zoho.</summary>
public sealed partial class ZeptoMailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly ZeptoMailOptions _options;

    public ZeptoMailSender(HttpClient httpClient, IOptions<ZeptoMailOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<EmailSendResult> SendAsync(Email email, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl.TrimEnd('/')}/v1.1/email");
        request.Headers.Authorization = new AuthenticationHeaderValue(ZeptoMailOptions.TokenScheme, _options.TokenValue);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var body = JsonSerializer.Serialize(new
        {
            from = new { address = email.FromAddress, name = email.FromName },
            to = new[] { new { email_address = new { address = email.ToAddress } } },
            subject = email.Subject,
            htmlbody = email.HtmlBody,
            track_opens = false,
            track_clicks = false
        });
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");

        try
        {
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.IsSuccessStatusCode) return EmailSendResult.Accepted;

            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            return new EmailSendResult($"ZeptoMail returned {(int)response.StatusCode} {FindErrorCodes(error)}".TrimEnd());
        }
        catch (HttpRequestException ex)
        {
            return new EmailSendResult($"couldn't reach ZeptoMail ({ex.HttpRequestError})");
        }
    }

    /// <summary>Only the codes, such as TM_3004, because the rest of the response can repeat the recipient's address.</summary>
    private static string FindErrorCodes(string error) =>
        string.Join(' ', ErrorCode().Matches(error).Select(m => m.Groups[1].Value).Distinct());

    [GeneratedRegex("\"([A-Z]{2,4}_[0-9]{2,5})\"")]
    private static partial Regex ErrorCode();
}
