namespace Herald.Function;

/// <summary>
/// The parts of Entra's EmailOtpSend event that Herald reads. The email address and the code are left out until something
/// uses them, so that they can't be logged by accident.
/// </summary>
public sealed record EmailOtpSendRequest(EmailOtpSendData? Data);

public sealed record EmailOtpSendData(AuthenticationContext? AuthenticationContext);

/// <param name="RequestType">For logging only: Entra has been reported to send signIn even for a sign-up.</param>
public sealed record AuthenticationContext(string? CorrelationId, string? RequestType);
