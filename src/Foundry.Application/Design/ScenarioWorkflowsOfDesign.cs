using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignScenarioWorkflows"/> (E3.1 to E3.5). <see cref="Compose"/> handles the composition:
/// the API ownership rule first, then at most <see cref="ScenarioFeatureReads.MostFeatures"/> feature files of at most
/// <see cref="ScenarioFeatureReads.LongestFeature"/> characters (the others, and any the Gherkin reader cannot read, counted
/// <c>feature</c>), the team's step patterns and what the contract offers a workflow, with the links the team declares and
/// those the domain deduces from the <c>Location</c> headers of the team space's traffic (at most
/// <see cref="LocationLinks.MostCalls"/> exchanges read); the domain composes one workflow per scenario and the writer writes
/// the document of each built one. After the workflows of the scenarios, one workflow per path of each lifecycle of the
/// contract (<c>state.transitions v1</c>, E3.5), its transitions described along the contract's and the team's links, its
/// steps grounded with the links of three sources, marked <c>state-transitions</c>. Nothing is stored. No entry point: the
/// Proposal adapter calls it through the published interface.
/// </summary>
public sealed class ScenarioWorkflowsOfDesign(
    IOwnedApis rights,
    IWorkflowContractsGateway contracts,
    IScenarioReaderGateway scenarios,
    IWorkflowTeamInputsGateway team,
    IGeneratedDocumentWriterGateway writer) : IDesignScenarioWorkflows
{
    private const string Gherkin = "gherkin";
    private const string StateTransitions = "state-transitions";

    public PublishedScenarioWorkflows ScenarioWorkflowsOf(TeamSpaceId teamSpaceId, PublishedContractDocument contract, ValueList<PublishedFeatureDocument> features) =>
        PublishedWorkflowViews.Scenario(Compose(
            teamSpaceId,
            new ContractDocument(contract.Name, contract.Content),
            features.Select(feature => new FeatureDocument(feature.Path, feature.Content)).ToValueList()));

    private ScenarioWorkflows Compose(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> documents)
    {
        rights.RequireChangeOf(teamSpaceId, contract);
        var read = ScenarioFeatureReads.Read(documents, scenarios.Read);
        var contractModel = contracts.Read(contract);
        var deduced = WorkflowLinkSources.Deduced(contractModel, team.Exchanges(teamSpaceId));
        var declared = TeamDeclaredLinks.Of(team.DeclaredLinks(teamSpaceId), contractModel);
        var linked = new LinkedContract(contractModel, declared.And(deduced.AsProducerLinks()));
        var composed = WorkflowComposer.Compose(read.Scenarios, Patterns(teamSpaceId), linked);
        var lifecycles = LifecycleComposer.Compose(
            LifecyclesOf(teamSpaceId, new LinkedContract(contractModel, declared)),
            linked,
            composed.Workflows.Select(workflow => workflow.Heading.Id.Value).ToHashSet());
        var workflows = composed.Workflows.Concat(lifecycles.Workflows).ToList();
        return new ScenarioWorkflows(
            composed.Workflows.Select(workflow => View(workflow, contractModel, Gherkin))
                .Concat(lifecycles.Workflows.Select(workflow => View(workflow, contractModel, StateTransitions)))
                .ToValueList(),
            new[]
            {
                new[] { new ScenarioWorkflows.UnreadView("feature", read.Unread) },
                [.. composed.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
                [.. lifecycles.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
            }.SelectMany(unread => unread).Where(unread => unread.Count > 0).ToValueList(),
            deduced.ChainedIn(workflows).Select(link => WorkflowViews.Deduced(link, contractModel)).ToValueList());
    }

    /// <summary>The view of a composed workflow: its document is written only when it is built.</summary>
    private ScenarioWorkflows.ScenarioWorkflowView View(ScenarioWorkflow workflow, WorkflowContract contract, string builtFrom) =>
        WorkflowViews.View(
            workflow,
            workflow.Heading.Title.Reference.Text(),
            workflow.Heading.Title.Reference.Feature,
            () => writer.Write(WorkflowDocument.Of(workflow, contract.Source).Mapping),
            builtFrom);

    /// <summary>None when the team switched <c>state.transitions</c> off in its config.yaml (E1.12).</summary>
    private Lifecycles LifecyclesOf(TeamSpaceId teamSpaceId, LinkedContract contract) =>
        team.DisabledAlgorithms(teamSpaceId).Disables(StateTransitionsV1.Algorithm)
            ? new Lifecycles([], new WorkflowOmissions([]))
            : StateTransitionsV1.Lifecycles(contract);

    private StepPatterns Patterns(TeamSpaceId teamSpaceId) =>
        StepPatterns.Of(
            [.. team.StepPatterns(teamSpaceId).Patterns
                .Select(mapping => new ScenarioMappings.PatternMapping(new StepPattern(mapping.Source), mapping.Operation))]);
}
