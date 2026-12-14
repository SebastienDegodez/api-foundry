using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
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

    public async ValueTask<PublishedScenarioWorkflows> ScenarioWorkflowsOfAsync(
        TeamSpaceId teamSpaceId, PublishedContractDocument contract, ValueList<PublishedFeatureDocument> features, CancellationToken cancellationToken) =>
        PublishedWorkflowViews.Scenario(await ComposeAsync(
            teamSpaceId,
            new ContractDocument(contract.Name, contract.Content),
            features.Select(feature => new FeatureDocument(feature.Path, feature.Content)).ToValueList(),
            cancellationToken));

    private ScenarioWorkflows Compose(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> documents)
    {
        rights.RequireChangeOf(teamSpaceId, contract);
        var read = ScenarioFeatureReads.Read(documents, scenarios.Read);
        var contractModel = contracts.Read(contract);
        var exchanges = team.Exchanges(teamSpaceId);
        var declaredLinks = team.DeclaredLinks(teamSpaceId);
        var patterns = team.StepPatterns(teamSpaceId);
        var disabled = team.DisabledAlgorithms(teamSpaceId);
        var composition = Composition.Of(read, contractModel, exchanges, declaredLinks, patterns, disabled);
        return View(composition, workflow => writer.Write(WorkflowDocument.Of(workflow, contractModel.Source).Mapping));
    }

    private async ValueTask<ScenarioWorkflows> ComposeAsync(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> documents, CancellationToken cancellationToken)
    {
        await rights.RequireChangeOfAsync(teamSpaceId, contract, cancellationToken);
        var read = ScenarioFeatureReads.Read(documents, await ReadScenariosAsync(documents, cancellationToken));
        var contractModel = await contracts.ReadAsync(contract, cancellationToken);
        var exchanges = await team.ExchangesAsync(teamSpaceId, cancellationToken);
        var declaredLinks = await team.DeclaredLinksAsync(teamSpaceId, cancellationToken);
        var patterns = await team.StepPatternsAsync(teamSpaceId, cancellationToken);
        var disabled = await team.DisabledAlgorithmsAsync(teamSpaceId, cancellationToken);
        var composition = Composition.Of(read, contractModel, exchanges, declaredLinks, patterns, disabled);
        var written = new Dictionary<ScenarioWorkflow, string>(ReferenceEqualityComparer.Instance);
        foreach (var workflow in composition.Built())
        {
            written[workflow] = await writer.WriteAsync(WorkflowDocument.Of(workflow, contractModel.Source).Mapping, cancellationToken);
        }

        return View(composition, workflow => written[workflow]);
    }

    /// <summary>
    /// The feature files the domain reads, read first and answered by lookup: the same bounds, the same unread count; a file
    /// beyond the bounds, or one the reader cannot read, is not in the lookup.
    /// </summary>
    private async ValueTask<Func<FeatureDocument, IReadOnlyList<Scenario>?>> ReadScenariosAsync(ValueList<FeatureDocument> documents, CancellationToken cancellationToken)
    {
        var read = new Dictionary<FeatureDocument, IReadOnlyList<Scenario>>(ReferenceEqualityComparer.Instance);
        foreach (var document in documents.Take(ScenarioFeatureReads.MostFeatures).Where(document => document.Content.Length <= ScenarioFeatureReads.LongestFeature))
        {
            try
            {
                read[document] = await scenarios.ReadAsync(document, cancellationToken);
            }
            catch (Exception unreadable) when (unreadable is not OutOfMemoryException and not OperationCanceledException)
            {
                // An unreadable file is counted unread, as the domain counts it.
            }
        }

        return document => read.GetValueOrDefault(document);
    }

    private static ScenarioWorkflows View(Composition composition, Func<ScenarioWorkflow, string> document) =>
        new(
            composition.Scenarios.Workflows.Select(workflow => View(workflow, document, Gherkin))
                .Concat(composition.Lifecycles.Workflows.Select(workflow => View(workflow, document, StateTransitions)))
                .ToValueList(),
            composition.Unread(),
            composition.Deduced.ChainedIn(composition.Workflows()).Select(link => WorkflowViews.Deduced(link, composition.Contract)).ToValueList());

    /// <summary>The view of a composed workflow: its document is asked only when it is built.</summary>
    private static ScenarioWorkflows.ScenarioWorkflowView View(ScenarioWorkflow workflow, Func<ScenarioWorkflow, string> document, string builtFrom) =>
        WorkflowViews.View(
            workflow,
            workflow.Heading.Title.Reference.Text(),
            workflow.Heading.Title.Reference.Feature,
            () => document(workflow),
            builtFrom);

    /// <summary>What the inputs compose, before any view: the workflows of the scenarios and of the lifecycles, what was not read, the links the traffic shows.</summary>
    private sealed record Composition(
        ScenarioFeatureReads.FeatureScenarios Read,
        WorkflowContract Contract,
        ComposedWorkflows Scenarios,
        ComposedWorkflows Lifecycles,
        DeducedLinks Deduced)
    {
        public static Composition Of(
            ScenarioFeatureReads.FeatureScenarios read, WorkflowContract contract, IReadOnlyList<ObservedExchange> exchanges, TeamLinks declaredLinks, MappedScenarios patterns, DisabledAlgorithms disabled)
        {
            var deduced = WorkflowLinkSources.Deduced(contract, exchanges);
            var declared = TeamDeclaredLinks.Of(declaredLinks, contract);
            var linked = new LinkedContract(contract, declared.And(deduced.AsProducerLinks()));
            var composed = WorkflowComposer.Compose(read.Scenarios, Patterns(patterns), linked);
            var lifecycles = LifecycleComposer.Compose(
                LifecyclesOf(disabled, new LinkedContract(contract, declared)),
                linked,
                composed.Workflows.Select(workflow => workflow.Heading.Id.Value).ToHashSet());
            return new Composition(read, contract, composed, lifecycles, deduced);
        }

        public IReadOnlyList<ScenarioWorkflow> Workflows() => [.. Scenarios.Workflows, .. Lifecycles.Workflows];

        public IEnumerable<ScenarioWorkflow> Built() => Workflows().Where(workflow => workflow.Built());

        public ValueList<ScenarioWorkflows.UnreadView> Unread() =>
            new[]
            {
                new[] { new ScenarioWorkflows.UnreadView("feature", Read.Unread) },
                [.. Scenarios.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
                [.. Lifecycles.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
            }.SelectMany(unread => unread).Where(unread => unread.Count > 0).ToValueList();

        /// <summary>None when the team switched <c>state.transitions</c> off in its config.yaml (E1.12).</summary>
        private static Lifecycles LifecyclesOf(DisabledAlgorithms disabled, LinkedContract contract) =>
            disabled.Disables(StateTransitionsV1.Algorithm)
                ? new Lifecycles([], new WorkflowOmissions([]))
                : StateTransitionsV1.Lifecycles(contract);

        private static StepPatterns Patterns(MappedScenarios mapped) =>
            StepPatterns.Of(
                [.. mapped.Patterns
                    .Select(mapping => new ScenarioMappings.PatternMapping(new StepPattern(mapping.Source), mapping.Operation))]);
    }
}
