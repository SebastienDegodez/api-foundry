using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull requests each team space opened to correct or update a contract, an append-only log (E1.13, PRD §11 Audit).
/// Additions only: a reader ignores what it does not know.
/// </summary>
public interface IContractChangeJournalGateway
{


    /// <summary>The asynchronous form of <see cref="Record"/>.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Deliveries"/>.</summary>
    ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
