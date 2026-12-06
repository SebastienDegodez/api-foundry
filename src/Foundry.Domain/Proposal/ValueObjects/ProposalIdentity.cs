using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Who a proposal is: its identifier within its team space (P-I4).</summary>
internal sealed record ProposalIdentity(ProposalId Id, TeamSpaceId TeamSpaceId)
{
    internal bool BelongsTo(TeamSpaceId other)
    {
        return TeamSpaceId.Equals(other);
    }
}
