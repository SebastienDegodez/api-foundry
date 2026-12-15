using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IContractChangeJournal"/>: forwards the clock, the write, the event of the opening and the log of
/// an entry the journal could not keep to the contract changes journal, the publisher of the domain events and
/// <see cref="IContractChangeLog"/>. It decides nothing and catches nothing: the rule is in <see cref="ContractChangeTraces"/>.
/// </summary>
internal sealed class ContractChangeJournal(IContractChangeJournalGateway journal, IDecisionClock clock, IContractChangeLog log, IDomainEventPublisher publisher)
    : IContractChangeJournal
{
    public DateTimeOffset Now() => clock.Now();

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken) =>
        journal.RecordAsync(teamSpaceId, delivered, cancellationToken);

    public Task PublishAsync(PullRequestOpened opened, CancellationToken cancellationToken) => publisher.PublishAsync(opened, cancellationToken);

    public void NotKept(string file, string? failure) => log.JournalNotKept(file, failure);
}
