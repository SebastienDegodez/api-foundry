using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port: the decisions of a team space's journal, read to find the opening of a pull request (E1.13). Read-only.</summary>
public interface IOpenedPullRequestSources
{
    /// <summary>The decisions of the team space, in the order they were journaled.</summary>
    ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
