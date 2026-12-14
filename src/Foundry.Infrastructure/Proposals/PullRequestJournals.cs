using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IPullRequestJournals"/>: forwards each read and write to the clock, the decision journal, the
/// delivered examples journal and the status reader. It decides nothing and catches nothing: the rule is in
/// <see cref="PullRequestTraces"/>.
/// </summary>
internal sealed class PullRequestJournals(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries,
    IDecisionClock clock, IExampleStatuses statuses) : IPullRequestJournals
{
    public DateTimeOffset Now() => clock.Now();

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken) =>
        journal.RecordAsync(teamSpaceId, decided, cancellationToken);

    public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        journal.DecisionsAsync(teamSpaceId, cancellationToken);

    public ExampleStatuses StatusesOf(ProposedFiles files) => statuses.Of(files);

    public ValueTask DeliverAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) =>
        deliveries.RecordAsync(teamSpaceId, opened, cancellationToken);
}
