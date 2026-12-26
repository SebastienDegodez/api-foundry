namespace Foundry.Domain.Access;

/// <summary>Refusal: a personal token lasts between a day and the longest duration allowed, 90 days or less (A6.1, A6.2), and always has an end.</summary>
public sealed class TokenDurationRefusedException(int longest) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TokenDurationRefused";

    /// <summary>The days a token may last at most.</summary>
    public int Longest { get; } = longest;
}
