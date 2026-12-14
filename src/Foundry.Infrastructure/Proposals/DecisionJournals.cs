using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IDecisionJournals"/>: forwards each read and write to the clock, the decision journal and the
/// automatic merge log. It decides nothing and catches nothing: the rule is in the use cases.
/// </summary>
internal sealed class DecisionJournals(IDecisionJournalGateway journal, IDecisionClock clock, IAutomaticMergeLog log) : IDecisionJournals
{
    public DateTimeOffset Now() => clock.Now();

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken) =>
        journal.RecordAsync(teamSpaceId, decided, cancellationToken);

    public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        journal.DecisionsAsync(teamSpaceId, cancellationToken);

    public void NotKept(string proposalId, string? failure) => log.AwaitsNextRetry(proposalId, failure);
}
