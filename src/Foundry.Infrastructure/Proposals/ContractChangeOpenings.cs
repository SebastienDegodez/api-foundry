using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Proposal's <see cref="IOpenedContractChanges"/>: forwards the read to the contract changes journal. It decides nothing.</summary>
internal sealed class ContractChangeOpenings(IContractChangeJournalGateway journal) : IOpenedContractChanges
{
    public ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        journal.DeliveriesAsync(teamSpaceId, cancellationToken);
}
