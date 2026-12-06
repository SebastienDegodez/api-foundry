namespace Foundry.Domain.Proposal;

/// <summary>Refusal of a submission whose items repeat a key (P-I3).</summary>
public sealed class DuplicateReviewItemException(ReviewItemKey key) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "DuplicateReviewItem";

    public ReviewItemKey Key { get; } = key;
}
