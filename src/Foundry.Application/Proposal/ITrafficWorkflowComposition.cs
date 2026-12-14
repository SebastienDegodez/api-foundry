using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the traffic workflows Test design composes from a contract and the team space's correlated traffic (E3.1, E3.4), read by
/// the preview and the download of the workflows of Proposal and decision. The synchronous member goes with the last synchronous
/// caller. Its adapter in Infrastructure calls Test design's published interface and translates its records.
/// </summary>
public interface ITrafficWorkflowComposition
{
    TrafficWorkflows Traffic(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation);

    /// <summary>The async twin of <see cref="Traffic"/>: the same workflows, composed without blocking.</summary>
    ValueTask<TrafficWorkflows> TrafficAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation, CancellationToken cancellationToken);
}
