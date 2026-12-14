using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull requests each team space opened to correct or update a contract, an append-only log (E1.13, PRD §11 Audit).
/// Additions only: a reader ignores what it does not know.
/// </summary>
public interface IContractChangeJournalGateway
{


    /// <summary>Appends the delivery to the journal of the team space.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken);

    /// <summary>The deliveries of the team space, in the order they were appended.</summary>
    ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
