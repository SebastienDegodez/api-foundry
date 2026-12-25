using Foundry.Application.Proposal.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The implementation of <see cref="IProposalTeamSpaces"/>: the team spaces the store keeps proposals of. No entry point.</summary>
public sealed class ProposalTeamSpaces(IKeptProposalsGateway proposals) : IProposalTeamSpaces
{
    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => proposals.TeamSpacesAsync(cancellationToken);
}
