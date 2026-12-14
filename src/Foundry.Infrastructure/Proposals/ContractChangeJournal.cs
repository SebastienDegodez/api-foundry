using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IContractChangeJournal"/>: forwards the clock and the write to the contract changes journal. It
/// decides nothing and catches nothing: the rule is in <see cref="ContractChangeTraces"/>.
/// </summary>
internal sealed class ContractChangeJournal(IContractChangeJournalGateway journal, IDecisionClock clock) : IContractChangeJournal
{
    public DateTimeOffset Now() => clock.Now();

    public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered) => journal.Record(teamSpaceId, delivered);
}
