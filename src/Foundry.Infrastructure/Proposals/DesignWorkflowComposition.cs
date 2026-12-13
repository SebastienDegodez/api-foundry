using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal and decision's port <see cref="IWorkflowComposition"/> answered by Test design's published queries
/// <see cref="IDesignScenarioWorkflows"/> (E3.3) and <see cref="IDesignTrafficWorkflows"/> (E3.1): the inputs are translated
/// into their plain records, and the plain records they answer are translated back into the workflow read models of the port
/// (§11 Isolation). Translation only: no decision.
/// </summary>
internal sealed class DesignWorkflowComposition(IDesignScenarioWorkflows scenarios, IDesignTrafficWorkflows traffic) : IWorkflowComposition
{
    public ScenarioWorkflows Scenario(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features) =>
        ToScenario(scenarios.ScenarioWorkflowsOf(
            teamSpaceId,
            new PublishedContractDocument(contract.Name, contract.Content),
            features.Select(feature => new PublishedFeatureDocument(feature.Path, feature.Content)).ToList()));

    public TrafficWorkflows Traffic(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation) =>
        ToTraffic(traffic.TrafficWorkflowsOf(
            teamSpaceId,
            new PublishedContractDocument(contract.Name, contract.Content),
            new PublishedCorrelation(correlation.Header, correlation.TraceFallback)));

    private static ScenarioWorkflows ToScenario(PublishedScenarioWorkflows published) => new(
        published.Workflows.Select(ToWorkflow).ToValueList(),
        published.Unread.Select(ToUnread).ToValueList(),
        published.DeducedLinks.Select(ToLink).ToValueList());

    private static TrafficWorkflows ToTraffic(PublishedTrafficWorkflows published) => new(
        published.Workflows.Select(view => new TrafficWorkflows.TrafficWorkflowView(
            ToWorkflow(view.Workflow),
            new TrafficWorkflows.JourneyView(
                view.Journey.Correlation,
                view.Journey.Review,
                view.Journey.Sessions,
                view.Journey.TraceSessions,
                view.Journey.Variants.Select(variant => new TrafficWorkflows.VariantView(variant.Operations, variant.Sessions, variant.TraceSessions)).ToValueList()))).ToValueList(),
        published.Unread.Select(ToUnread).ToValueList());

    private static ScenarioWorkflows.ScenarioWorkflowView ToWorkflow(PublishedScenarioWorkflows.ScenarioWorkflowView view) => new(
        view.Scenario,
        view.Name,
        view.Feature,
        view.WorkflowId,
        view.Built,
        view.File,
        view.Steps.Select(ToStep).ToValueList(),
        view.Document,
        view.BuiltFrom);

    private static ScenarioWorkflows.WorkflowStepView ToStep(PublishedScenarioWorkflows.WorkflowStepView step) => new(
        step.Position,
        step.Text,
        step.StepId,
        step.Operation,
        step.Example,
        step.Inputs.Select(input => new ScenarioWorkflows.StepInputView(input.Parameter, input.In, input.FromStep, input.Output, input.Origin)).ToValueList(),
        step.Outputs.Select(output => new ScenarioWorkflows.StepOutputView(output.Name, output.Expression, output.Origin)).ToValueList(),
        step.Criteria,
        step.Flag,
        step.Detail);

    private static ScenarioWorkflows.DeducedLinkView ToLink(PublishedScenarioWorkflows.DeducedLinkView link) => new(
        link.Operation,
        link.Status,
        link.Target,
        link.TargetId,
        link.Parameters.Select(parameter => new ScenarioWorkflows.LinkParameterView(parameter.Name, parameter.Expression)).ToValueList(),
        link.Calls);

    private static ScenarioWorkflows.UnreadView ToUnread(PublishedScenarioWorkflows.UnreadView unread) => new(unread.Kind, unread.Count);
}
