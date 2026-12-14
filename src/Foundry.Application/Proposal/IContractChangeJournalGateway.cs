using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull requests each team space opened to correct or update a contract, an append-only log (E1.13, PRD §11 Audit).
/// Additions only: a reader ignores what it does not know.
/// </summary>
public interface IContractChangeJournalGateway
{
    /// <summary>Keeps this delivery in the team space's journal.</summary>
    void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered);

    /// <summary>The deliveries the team space's journal holds, in the order they were kept.</summary>
    IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId);

    /// <summary>The asynchronous form of <see cref="Record"/>.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Deliveries"/>.</summary>
    ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
