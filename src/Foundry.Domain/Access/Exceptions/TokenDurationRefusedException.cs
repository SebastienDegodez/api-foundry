namespace Foundry.Domain.Access;

/// <summary>Refusal: a personal token lasts between a day and 90 days, and always has an end (A6.1).</summary>
public sealed class TokenDurationRefusedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TokenDurationRefused";
}
