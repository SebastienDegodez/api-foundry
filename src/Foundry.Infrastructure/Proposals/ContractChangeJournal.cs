using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IContractChangeJournal"/>: forwards the clock, the write and the log of an entry the journal could
/// not keep to the contract changes journal and to <see cref="IContractChangeLog"/>. It decides nothing and catches nothing:
/// the rule is in <see cref="ContractChangeTraces"/>.
/// </summary>
internal sealed class ContractChangeJournal(IContractChangeJournalGateway journal, IDecisionClock clock, IContractChangeLog log)
    : IContractChangeJournal
{
    public DateTimeOffset Now() => clock.Now();

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken) =>
        journal.RecordAsync(teamSpaceId, delivered, cancellationToken);

    public void NotKept(string file, string? failure) => log.JournalNotKept(file, failure);
}
