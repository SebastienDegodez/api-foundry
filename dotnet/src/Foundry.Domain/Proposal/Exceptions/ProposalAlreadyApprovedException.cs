namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of a decision on an item of an approved proposal (P-I2): its snapshot is frozen, so no decision can
/// change what it delivers.
/// </summary>
public sealed class ProposalAlreadyApprovedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ProposalAlreadyApproved";
}
