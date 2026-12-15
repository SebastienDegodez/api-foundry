using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Proposal's <see cref="IOpenedPullRequestSources"/>: forwards the read to the decision journal. It decides nothing.</summary>
internal sealed class OpenedPullRequestSources(IDecisionJournalGateway journal) : IOpenedPullRequestSources
{
    public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        journal.DecisionsAsync(teamSpaceId, cancellationToken);
}
