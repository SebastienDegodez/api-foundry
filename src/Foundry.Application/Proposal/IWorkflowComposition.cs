using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the workflows Test design composes from a contract, its Gherkin scenarios (E3.3) or its traffic (E3.1), read by the
/// preview and the download of the workflows of Proposal and decision. Synchronous while its callers are. Its adapter in
/// Infrastructure calls Test design's published interface and translates its records.
/// </summary>
public interface IWorkflowComposition
{
    ScenarioWorkflows Scenario(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features);

    TrafficWorkflows Traffic(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation);
}
