using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the pull requests each team space opened to correct or update a contract, as the team reads them (E1.13, PRD
/// §11 Audit). Reads only.
/// </summary>
public interface IKeptContractChangesGateway
{
    /// <summary>The deliveries of the team space, in the order they were appended.</summary>
    ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
