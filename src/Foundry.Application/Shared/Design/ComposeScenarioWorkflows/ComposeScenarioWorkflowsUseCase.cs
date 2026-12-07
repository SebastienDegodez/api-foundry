using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Handles <see cref="ComposeScenarioWorkflowsQuery"/> (E3.1 to E3.4): the API ownership rule first, then at most
/// <see cref="ScenarioFeatureReader.MostFeatures"/> feature files of at most <see cref="ScenarioFeatureReader.LongestFeature"/> characters (the others, and any the
/// Gherkin reader cannot read, counted <c>feature</c>), the team's step patterns and what the contract offers a workflow,
/// with the links the team declares and those the domain deduces from the <c>Location</c> headers of the team space's
/// traffic (at most <see cref="LocationLinks.MostCalls"/> exchanges read); the domain composes one workflow per scenario
/// and the writer writes the document of each built one. After the workflows of the scenarios, one workflow per path of
/// each lifecycle of the contract (<c>state.transitions v1</c>, E3.5), its transitions described along the contract's and
/// the team's links, its steps grounded with the links of three sources, marked <c>state-transitions</c>. Nothing is stored.
/// </summary>
public sealed class ComposeScenarioWorkflowsUseCase(
    ApiChangeRights rights,
    IWorkflowContractsGateway contracts,
    ScenarioFeatureReader features,
    IWorkflowTeamInputsGateway team,
    WorkflowViewBuilder views)
{
    private const string Gherkin = "gherkin";
    private const string StateTransitions = "state-transitions";

    public ScenarioWorkflows Compose(ComposeScenarioWorkflowsQuery query)
    {
        rights.RequireChangeOf(query.TeamSpaceId, query.Contract);
        var read = features.Read(query.Features);
        var contract = contracts.Read(query.Contract);
        var deduced = WorkflowLinkSources.Deduced(contract, team.Exchanges(query.TeamSpaceId));
        var declared = TeamDeclaredLinks.Of(team.DeclaredLinks(query.TeamSpaceId), contract);
        var linked = new LinkedContract(contract, declared.And(deduced.AsProducerLinks()));
        var composed = WorkflowComposer.Compose(read.Scenarios, Patterns(query), linked);
        var lifecycles = LifecycleComposer.Compose(
            LifecyclesOf(query, new LinkedContract(contract, declared)),
            linked,
            composed.Workflows.Select(workflow => workflow.Heading.Id.Value).ToHashSet());
        var workflows = composed.Workflows.Concat(lifecycles.Workflows).ToList();
        return new ScenarioWorkflows(
            composed.Workflows.Select(workflow => views.View(workflow, contract, Gherkin))
                .Concat(lifecycles.Workflows.Select(workflow => views.View(workflow, contract, StateTransitions)))
                .ToValueList(),
            new[]
            {
                new[] { new ScenarioWorkflows.UnreadView("feature", read.Unread) },
                [.. composed.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
                [.. lifecycles.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
            }.SelectMany(unread => unread).Where(unread => unread.Count > 0).ToValueList(),
            deduced.ChainedIn(workflows).Select(link => WorkflowViewBuilder.View(link, contract)).ToValueList());
    }

    /// <summary>None when the team switched <c>state.transitions</c> off in its config.yaml (E1.12).</summary>
    private Lifecycles LifecyclesOf(ComposeScenarioWorkflowsQuery query, LinkedContract contract) =>
        team.DisabledAlgorithms(query.TeamSpaceId).Disables(StateTransitionsV1.Algorithm)
            ? new Lifecycles([], new WorkflowOmissions([]))
            : StateTransitionsV1.Lifecycles(contract);

    private StepPatterns Patterns(ComposeScenarioWorkflowsQuery query) =>
        StepPatterns.Of(
            [.. team.StepPatterns(query.TeamSpaceId).Patterns
                .Select(mapping => new ScenarioMappings.PatternMapping(new StepPattern(mapping.Source), mapping.Operation))]);
}
