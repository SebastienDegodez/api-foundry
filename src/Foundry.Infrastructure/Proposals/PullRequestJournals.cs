using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IPullRequestJournals"/>: forwards each read and write to the clock, the decision journal, the
/// delivered examples journal, the status reader, the publisher of the domain events and the log. It decides nothing and
/// catches nothing: the rule is in <see cref="PullRequestTraces"/>.
/// </summary>
internal sealed class PullRequestJournals(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries,
    IDecisionClock clock, IExampleStatuses statuses, IDomainEventPublisher publisher, IPullRequestLog log) : IPullRequestJournals
{
    public DateTimeOffset Now() => clock.Now();

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken) =>
        journal.RecordAsync(teamSpaceId, decided, cancellationToken);

    public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        journal.DecisionsAsync(teamSpaceId, cancellationToken);

    public ExampleStatuses StatusesOf(ProposedFiles files) => statuses.Of(files);

    public ValueTask DeliverAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) =>
        deliveries.RecordAsync(teamSpaceId, opened, cancellationToken);

    public Task PublishAsync(PullRequestOpened opened, CancellationToken cancellationToken) => publisher.PublishAsync(opened, cancellationToken);

    public Task PublishAsync(ProposalPullRequestOpened opened, CancellationToken cancellationToken) => publisher.PublishAsync(opened, cancellationToken);

    public void JournalNotKept(string proposalId, string? failure) => log.JournalNotKept(proposalId, failure);

    public void DeliveredExamplesNotKept(string proposalId, string? failure) => log.DeliveredExamplesNotKept(proposalId, failure);

    public void DeliveredExamplesNotPinned(string proposalId) => log.DeliveredExamplesNotPinned(proposalId);
}
