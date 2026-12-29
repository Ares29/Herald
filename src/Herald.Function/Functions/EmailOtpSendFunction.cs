using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Herald.Function.Functions;

public sealed class EmailOtpSendFunction
{
    private readonly EntraTokenValidator _tokenValidator;
    private readonly ILogger<EmailOtpSendFunction> _logger;

    public EmailOtpSendFunction(EntraTokenValidator tokenValidator, ILogger<EmailOtpSendFunction> logger)
    {
        _tokenValidator = tokenValidator;
        _logger = logger;
    }

    /// <summary>
    /// Entra calls this to send a verification code. It doesn't send anything yet: it always answers 503 to a valid call,
    /// so that Entra falls back to Microsoft's email. That proves both the call and the fallback.
    /// Never log the code, the email address, the token or the body.
    /// </summary>
    [Function(nameof(EmailOtpSendFunction))]
    public async Task<IActionResult> RunAsync(
        // Anonymous because the token check is the protection.
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "email-otp-send")] HttpRequest request)
    {
        var startedAt = Stopwatch.GetTimestamp();

        // Before reading the body, so that an unknown caller can't make us process one.
        var token = await _tokenValidator.ValidateAsync(request.Headers.Authorization);
        if (!token.IsValid)
        {
            _logger.LogWarning(
                "EmailOtpSend rejected: failed check {FailedCheck}, token version {TokenVersion}, iss {Issuer}, aud {Audience}, azp/appid {Caller}, {ElapsedMs} ms",
                token.FailedCheck, token.Version, token.Issuer, token.Audience, token.Caller, ElapsedMs(startedAt));
            return new UnauthorizedResult();
        }

        AuthenticationContext? context;
        try
        {
            var body = await JsonSerializer.DeserializeAsync<EmailOtpSendRequest>(request.Body, JsonSerializerOptions.Web);
            context = body?.Data?.AuthenticationContext;
        }
        catch (JsonException)
        {
            // The exception isn't logged, because its message can quote the body.
            _logger.LogWarning(
                "EmailOtpSend outcome {Outcome}, token version {TokenVersion}, {ElapsedMs} ms",
                "unreadable body", token.Version, ElapsedMs(startedAt));
            return new BadRequestResult();
        }

        _logger.LogInformation(
            "EmailOtpSend outcome {Outcome}, correlation ID {CorrelationId}, request type {RequestType}, token version {TokenVersion}, {ElapsedMs} ms",
            "token valid, deliberately returned 503", context?.CorrelationId, context?.RequestType, token.Version, ElapsedMs(startedAt));
        return new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
    }

    private static long ElapsedMs(long startedAt) => (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
}
