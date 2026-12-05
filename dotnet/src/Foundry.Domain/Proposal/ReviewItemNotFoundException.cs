namespace Foundry.Domain.Proposal;

/// <summary>Refusal of a decision on an item the proposal does not hold (P-I3).</summary>
public sealed class ReviewItemNotFoundException(ReviewItemKey key) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ReviewItemNotFound";

    public ReviewItemKey Key { get; } = key;
}
