namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of an edit of the pull request description once the proposal is approved (P-I6): the approved snapshot
/// holds the description as reviewed.
/// </summary>
public sealed class PullRequestDescriptionFrozenException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PullRequestDescriptionFrozen";
}
