using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the traffic workflows Test design composes from a contract and the team space's correlated traffic (E3.1, E3.4), read by
/// the preview and the download of the workflows of Proposal and decision. Synchronous while its callers are. Its adapter in
/// Infrastructure calls Test design's published interface and translates its records.
/// </summary>
public interface ITrafficWorkflowComposition
{
    TrafficWorkflows Traffic(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation);
}
