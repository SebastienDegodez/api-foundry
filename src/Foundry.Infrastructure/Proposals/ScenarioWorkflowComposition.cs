using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal and decision's port <see cref="IScenarioWorkflowComposition"/> answered by Test design's published query
/// <see cref="IDesignScenarioWorkflows"/> (E3.3): the inputs are translated into its plain records, and the plain records it
/// answers are translated back into the scenario workflow read models of the port (§11 Isolation). Translation only: no
/// decision.
/// </summary>
internal sealed class ScenarioWorkflowComposition(IDesignScenarioWorkflows scenarios) : IScenarioWorkflowComposition
{
    public ScenarioWorkflows Scenario(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features) =>
        ToScenario(scenarios.ScenarioWorkflowsOf(
            teamSpaceId,
            new PublishedContractDocument(contract.Name, contract.Content),
            features.Select(feature => new PublishedFeatureDocument(feature.Path, feature.Content)).ToValueList()));

    public async ValueTask<ScenarioWorkflows> ScenarioAsync(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features, CancellationToken cancellationToken) =>
        ToScenario(await scenarios.ScenarioWorkflowsOfAsync(
            teamSpaceId,
            new PublishedContractDocument(contract.Name, contract.Content),
            features.Select(feature => new PublishedFeatureDocument(feature.Path, feature.Content)).ToValueList(),
            cancellationToken));

    private static ScenarioWorkflows ToScenario(PublishedScenarioWorkflows published) => new(
        published.Workflows.Select(view => PublishedWorkflowTranslation.ToWorkflow(view)).ToValueList(),
        published.Unread.Select(PublishedWorkflowTranslation.ToUnread).ToValueList(),
        published.DeducedLinks.Select(ToLink).ToValueList());

    private static ScenarioWorkflows.DeducedLinkView ToLink(PublishedScenarioWorkflows.DeducedLinkView link) => new(
        link.Operation,
        link.Status,
        link.Target,
        link.TargetId,
        link.Parameters.Select(parameter => new ScenarioWorkflows.LinkParameterView(parameter.Name, parameter.Expression)).ToValueList(),
        link.Calls);
}
