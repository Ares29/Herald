namespace Herald.Function;

/// <summary>The parts of Entra's EmailOtpSend event that Herald reads.</summary>
public sealed record EmailOtpSendRequest(EmailOtpSendData? Data);

public sealed record EmailOtpSendData(OtpContext? OtpContext, AuthenticationContext? AuthenticationContext);

/// <summary>A class rather than a record, so that logging one can't print the address or the code.</summary>
public sealed class OtpContext
{
    /// <summary>The email address to send the code to.</summary>
    public string? Identifier { get; init; }

    public string? OneTimeCode { get; init; }
}

/// <param name="RequestType">For logging only: Entra sends signIn even for a sign-up.</param>
public sealed record AuthenticationContext(string? CorrelationId, string? RequestType);
