namespace Foundry.Domain.Proposal;

/// <summary>
/// No proposal has this identifier in this team space (P-I4); a proposal of another team space is indistinguishable
/// from an absent one.
/// </summary>
public sealed class ProposalNotFoundException(ProposalId proposalId) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ProposalNotFound";

    public ProposalId ProposalId { get; } = proposalId;
}
