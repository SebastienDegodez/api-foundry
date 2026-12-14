using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (E3.1 to E3.5): the Arazzo workflow of each Gherkin scenario of these feature
/// documents on this contract, and of each path of its lifecycles, as plain records. Synchronous while the downstream port
/// it serves is. Implemented by <see cref="ScenarioWorkflowsOfDesign"/>.
/// </summary>
public interface IDesignScenarioWorkflows
{
    PublishedScenarioWorkflows ScenarioWorkflowsOf(TeamSpaceId teamSpaceId, PublishedContractDocument contract, ValueList<PublishedFeatureDocument> features);

    /// <summary>The async twin of <see cref="ScenarioWorkflowsOf"/>: the same workflows, composed without blocking.</summary>
    ValueTask<PublishedScenarioWorkflows> ScenarioWorkflowsOfAsync(
        TeamSpaceId teamSpaceId, PublishedContractDocument contract, ValueList<PublishedFeatureDocument> features, CancellationToken cancellationToken);
}
