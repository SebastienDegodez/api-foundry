using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the decision journal of each team space, as the team reads it (E1.13, PRD §11 Audit). Reads only.
/// </summary>
public interface IKeptDecisionsGateway
{
    /// <summary>The decisions of the team space, in the order they were appended.</summary>
    ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
