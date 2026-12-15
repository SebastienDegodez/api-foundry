using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port: the deliveries of a team space's contract changes journal, read to find the opening of a pull request (E1.13). Read-only.</summary>
public interface IOpenedContractChanges
{
    /// <summary>The deliveries of the team space, in the order they were journaled.</summary>
    ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
