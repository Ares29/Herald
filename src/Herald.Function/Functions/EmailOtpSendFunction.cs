using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Herald.Function.Functions;

/// <summary>
/// Entra calls this to send a verification code. Any answer other than 200 makes Entra send Microsoft's own email instead,
/// so a failure must never be reported as a success.
/// Never log the code, the email address, the token or the body.
/// </summary>
public sealed class EmailOtpSendFunction
{
    /// <summary>Entra gives up after 2 seconds, so answer before then.</summary>
    private static readonly TimeSpan TimeBudget = TimeSpan.FromMilliseconds(1700);

    /// <summary>Despite the action's name, this tells Entra that the email has been sent.</summary>
    private const string SentResponse =
        """{"data":{"@odata.type":"microsoft.graph.OnOtpSendResponseData","actions":[{"@odata.type":"microsoft.graph.OtpSend.continueWithDefaultBehavior"}]}}""";

    private readonly EntraTokenValidator _tokenValidator;
    private readonly VerificationEmailService _emailService;
    private readonly ILogger<EmailOtpSendFunction> _logger;

    public EmailOtpSendFunction(
        EntraTokenValidator tokenValidator,
        VerificationEmailService emailService,
        ILogger<EmailOtpSendFunction> logger)
    {
        _tokenValidator = tokenValidator;
        _emailService = emailService;
        _logger = logger;
    }

    [Function(nameof(EmailOtpSendFunction))]
    public async Task<IActionResult> RunAsync(
        // Anonymous because the token check is the protection.
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "email-otp-send")] HttpRequest request)
    {
        var startedAt = Stopwatch.GetTimestamp();

        // Also ends when Entra hangs up, because it then retries or sends Microsoft's email.
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(request.HttpContext.RequestAborted);
        budget.CancelAfter(TimeBudget);

        AuthenticationContext? context = null;
        try
        {
            // Before reading the body, so that an unknown caller can't make us process one.
            var token = await _tokenValidator.ValidateAsync(request.Headers.Authorization).WaitAsync(budget.Token);
            if (!token.IsValid)
            {
                _logger.LogWarning(
                    "EmailOtpSend rejected: failed check {FailedCheck}, token version {TokenVersion}, iss {Issuer}, aud {Audience}, azp/appid {Caller}, {ElapsedMs} ms",
                    token.FailedCheck, token.Version, token.Issuer, token.Audience, token.Caller, ElapsedMs(startedAt));
                return new UnauthorizedResult();
            }

            var data = await ReadDataAsync(request, budget.Token);
            context = data?.AuthenticationContext;

            var address = data?.OtpContext?.Identifier;
            var code = data?.OtpContext?.OneTimeCode;
            if (string.IsNullOrWhiteSpace(address) || string.IsNullOrEmpty(code) || !code.All(char.IsAsciiDigit))
            {
                LogOutcome(LogLevel.Warning, "unusable request body", context, startedAt);
                return new BadRequestResult();
            }

            var result = await _emailService.SendAsync(address, code, budget.Token);
            if (!result.IsAccepted)
            {
                LogOutcome(LogLevel.Error, $"not sent, {result.Failure}", context, startedAt);
                return new StatusCodeResult(StatusCodes.Status502BadGateway);
            }

            LogOutcome(LogLevel.Information, "sent", context, startedAt);
            return new ContentResult { Content = SentResponse, ContentType = "application/json", StatusCode = StatusCodes.Status200OK };
        }
        catch (OperationCanceledException) when (budget.IsCancellationRequested)
        {
            var reason = request.HttpContext.RequestAborted.IsCancellationRequested ? "Entra hung up" : "out of time";
            LogOutcome(LogLevel.Error, $"not sent, {reason}", context, startedAt);
            return new StatusCodeResult(StatusCodes.Status502BadGateway);
        }
    }

    /// <summary>Returns null if the body isn't readable JSON. The error isn't logged, because it can quote the body.</summary>
    private static async Task<EmailOtpSendData?> ReadDataAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var body = await JsonSerializer.DeserializeAsync<EmailOtpSendRequest>(
                request.Body, JsonSerializerOptions.Web, cancellationToken);
            return body?.Data;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void LogOutcome(LogLevel level, string outcome, AuthenticationContext? context, long startedAt) =>
        _logger.Log(
            level,
            "EmailOtpSend outcome {Outcome}, correlation ID {CorrelationId}, request type {RequestType}, {ElapsedMs} ms",
            outcome, context?.CorrelationId, context?.RequestType, ElapsedMs(startedAt));

    private static long ElapsedMs(long startedAt) => (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
}
