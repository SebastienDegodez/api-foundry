using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the scenario workflows Test design composes from a contract and its Gherkin feature files (E3.3), read by the preview
/// and the download of the workflows of Proposal and decision. Synchronous while its callers are. Its adapter in Infrastructure
/// calls Test design's published interface and translates its records.
/// </summary>
public interface IScenarioWorkflowComposition
{
    ScenarioWorkflows Scenario(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features);
}
