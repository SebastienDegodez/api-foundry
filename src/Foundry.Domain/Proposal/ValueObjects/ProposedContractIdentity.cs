using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Who a proposed contract is: its identifier within the team space that owns its flow (P-I4).</summary>
internal sealed record ProposedContractIdentity(ProposedContractId Id, TeamSpaceId TeamSpaceId)
{
    internal bool BelongsTo(TeamSpaceId other)
    {
        return TeamSpaceId.Equals(other);
    }

    /// <summary>The proposal the decision journal files a decision on this contract under: the same text as its id.</summary>
    internal ProposalId JournalProposal()
    {
        return new ProposalId(Id.Value);
    }

    internal void RecordTo(IProposedContractRecording recording)
    {
        recording.Identity(Id, TeamSpaceId);
    }
}
