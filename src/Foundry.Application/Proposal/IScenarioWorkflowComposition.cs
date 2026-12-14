using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the scenario workflows Test design composes from a contract and its Gherkin feature files (E3.3), read by the preview
/// and the download of the workflows of Proposal and decision. The synchronous member goes with the last synchronous caller.
/// Its adapter in Infrastructure
/// calls Test design's published interface and translates its records.
/// </summary>
public interface IScenarioWorkflowComposition
{
    ScenarioWorkflows Scenario(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features);

    /// <summary>The async twin of <see cref="Scenario"/>: the same workflows, composed without blocking.</summary>
    ValueTask<ScenarioWorkflows> ScenarioAsync(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features, CancellationToken cancellationToken);
}
