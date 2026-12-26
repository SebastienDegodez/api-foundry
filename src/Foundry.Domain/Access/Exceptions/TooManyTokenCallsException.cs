namespace Foundry.Domain.Access;

/// <summary>Refusal: a personal token called as often as it may in this minute of the clock (NFR-A04); it serves again at the next one.</summary>
public sealed class TooManyTokenCallsException(int retryAfterSeconds) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TooManyTokenCalls";

    /// <summary>The seconds left until the next minute, one at least.</summary>
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
