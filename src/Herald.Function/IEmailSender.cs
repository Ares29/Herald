namespace Herald.Function;

public interface IEmailSender
{
    /// <summary>
    /// Returns once the provider has accepted or refused the email, or couldn't be reached. Cancelling throws
    /// <see cref="OperationCanceledException"/>, and the provider may still have accepted it.
    /// </summary>
    Task<EmailSendResult> SendAsync(Email email, CancellationToken cancellationToken);
}

/// <summary>A class rather than a record, so that logging one can't print the address or the code.</summary>
public sealed class Email
{
    public required string FromAddress { get; init; }

    public required string FromName { get; init; }

    public required string ToAddress { get; init; }

    public required string Subject { get; init; }

    public required string HtmlBody { get; init; }
}

/// <param name="Failure">Why the email wasn't accepted, safe to log, or null if it was.</param>
public sealed record EmailSendResult(string? Failure)
{
    public static readonly EmailSendResult Accepted = new((string?)null);

    public bool IsAccepted => Failure is null;
}
