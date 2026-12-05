namespace Foundry.Domain.Languages;

/// <summary>Refusal: no proposal of this team space carries this identifier.</summary>
public sealed class ProposalNotFoundException(ProposalId proposalId) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ProposalNotFound";

    public ProposalId ProposalId { get; } = proposalId;
}
