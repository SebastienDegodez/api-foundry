using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Handles <see cref="ComposeScenarioWorkflowsQuery"/> (E3.1 to E3.4): the API ownership rule first, then at most
/// <see cref="MostFeatures"/> feature files of at most <see cref="LongestFeature"/> characters (the others, and any the
/// Gherkin reader cannot read, counted <c>feature</c>), the team's step patterns and what the contract offers a workflow,
/// with the links the team declares and those the domain deduces from the <c>Location</c> headers of the team space's
/// traffic (at most <see cref="LocationLinks.MostCalls"/> exchanges read); the domain composes one workflow per scenario
/// and the writer writes the document of each built one. After the workflows of the scenarios, one workflow per path of
/// each lifecycle of the contract (<c>state.transitions v1</c>, E3.5), its transitions described along the contract's and
/// the team's links, its steps grounded with the links of three sources, marked <c>state-transitions</c>. Nothing is stored.
/// </summary>
public sealed class ComposeScenarioWorkflowsUseCase
{
    internal const int MostFeatures = 20;
    internal const int LongestFeature = 256 * 1024;
    private const string Gherkin = "gherkin";
    private const string StateTransitions = "state-transitions";

    private readonly ApiChangeRights rights;
    private readonly IScenarioReaderGateway scenarioReader;
    private readonly RetrieveGherkinMappingsUseCase mappings;
    private readonly IWorkflowContractsGateway contracts;
    private readonly IGeneratedDocumentWriterGateway writer;
    private readonly WorkflowLinkSources links;
    private readonly RetrieveDisabledAlgorithmsUseCase disabled;

    public ComposeScenarioWorkflowsUseCase(
        ApiChangeRights rights,
        IScenarioReaderGateway scenarioReader,
        RetrieveGherkinMappingsUseCase mappings,
        IWorkflowContractsGateway contracts,
        IGeneratedDocumentWriterGateway writer,
        RetrieveTeamLinksUseCase teamLinks,
        ListObservedExchangesUseCase observedExchanges,
        RetrieveDisabledAlgorithmsUseCase disabled)
    {
        this.disabled = disabled;
        this.rights = rights;
        this.scenarioReader = scenarioReader;
        this.mappings = mappings;
        this.contracts = contracts;
        this.writer = writer;
        links = new WorkflowLinkSources(teamLinks, observedExchanges);
    }

    public ScenarioWorkflows Compose(ComposeScenarioWorkflowsQuery query)
    {
        rights.RequireChangeOf(query.TeamSpaceId, query.Contract);
        var read = query.Features.Take(MostFeatures).Select(Scenarios).ToList();
        var scenarios = read.OfType<IReadOnlyList<Scenario>>().SelectMany(found => found).ToList();
        var unreadFeatures = query.Features.Count - read.Count(found => found is not null);
        var contract = contracts.Read(query.Contract);
        var deduced = WorkflowLinkSources.Deduced(contract, links.Exchanges(query.TeamSpaceId));
        var declared = links.Declared(query.TeamSpaceId, contract);
        var linked = new LinkedContract(contract, declared.And(deduced.AsProducerLinks()));
        var composed = WorkflowComposer.Compose(scenarios, Patterns(query), linked);
        var lifecycles = LifecycleComposer.Compose(
            LifecyclesOf(query, new LinkedContract(contract, declared)),
            linked,
            composed.Workflows.Select(workflow => workflow.Heading.Id.Value).ToHashSet());
        var workflows = composed.Workflows.Concat(lifecycles.Workflows).ToList();
        return new ScenarioWorkflows(
            composed.Workflows.Select(workflow => View(workflow, contract, Gherkin))
                .Concat(lifecycles.Workflows.Select(workflow => View(workflow, contract, StateTransitions)))
                .ToValueList(),
            new[]
            {
                new[] { new ScenarioWorkflows.UnreadView("feature", unreadFeatures) },
                [.. composed.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
                [.. lifecycles.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count))],
            }.SelectMany(unread => unread).Where(unread => unread.Count > 0).ToValueList(),
            deduced.ChainedIn(workflows).Select(link => View(link, contract)).ToValueList());
    }

    /// <summary>None when the team switched <c>state.transitions</c> off in its config.yaml (E1.12).</summary>
    private Lifecycles LifecyclesOf(ComposeScenarioWorkflowsQuery query, LinkedContract contract) =>
        disabled.Handle(new RetrieveDisabledAlgorithmsQuery(query.TeamSpaceId)).Disables(StateTransitionsV1.Algorithm)
            ? new Lifecycles([], new WorkflowOmissions([]))
            : StateTransitionsV1.Lifecycles(contract);

    private static ScenarioWorkflows.DeducedLinkView View(DeducedLink deduced, WorkflowContract contract)
    {
        var link = deduced.Link.Link.Link;
        var producer = deduced.Link.Operation;
        // Stryker disable once Linq : a deduced link's producer is an operation of this contract (LocationLinks.Deduce matches its templates), First never misses
        return new ScenarioWorkflows.DeducedLinkView(
            producer.Value,
            contract.Operations.Operations.FirstOrDefault(operation => operation.Key.Equals(producer))?.Facts.Behaviour.Answer.Success is { } success
                ? success.Code.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : string.Empty,
            link.Target.Operation?.Value ?? string.Empty,
            link.Target.Identifier ?? string.Empty,
            link.Parameters.Select(parameter => new ScenarioWorkflows.LinkParameterView(parameter.Name, parameter.Expression)).ToValueList(),
            deduced.Calls);
    }

    private IReadOnlyList<Scenario>? Scenarios(FeatureDocument feature)
    {
        if (feature.Content.Length > LongestFeature)
        {
            return null;
        }

        try
        {
            return scenarioReader.Read(feature);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }

    // Stryker disable once Logical : GherkinMapping refuses a blank source and a missing operation, the filter keeps every mapping either way
    private StepPatterns Patterns(ComposeScenarioWorkflowsQuery query) =>
        StepPatterns.Of(
            [.. mappings.Retrieve(new RetrieveGherkinMappingsQuery(query.TeamSpaceId)).Patterns
                .Where(mapping => !string.IsNullOrWhiteSpace(mapping.Source) && mapping.Operation is not null)
                .Select(mapping => new ScenarioMappings.PatternMapping(new StepPattern(mapping.Source), mapping.Operation))]);

    private ScenarioWorkflows.ScenarioWorkflowView View(ScenarioWorkflow workflow, WorkflowContract contract, string builtFrom) =>
        WorkflowViews.View(
            workflow,
            workflow.Heading.Title.Reference.Text(),
            workflow.Heading.Title.Reference.Feature,
            () => writer.Write(WorkflowDocument.Of(workflow, contract.Source).Mapping),
            builtFrom);
}
