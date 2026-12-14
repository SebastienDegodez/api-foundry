using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignTrafficWorkflows"/> (E3.1, E3.2, E3.4, §14 H9). <see cref="Compose"/> handles the
/// composition: the API ownership rule first, then the correlation the person chose (<see cref="CorrelationHeaderInvalidException"/>),
/// what the contract offers a workflow and the <c>2xx</c> exchanges the team space keeps, each read as a call and what
/// correlates it: the value of the correlation header in its request, else in its response, and its trace id. The domain
/// finds the journeys (<see cref="JourneyFinder"/>) and grounds the proposed sequence of each as a scenario's steps, its links
/// from the contract, the team and the <c>Location</c> header; the writer writes the document of each built one. No value of
/// the traffic leaves: only operations, names and counts (§11 Données). Nothing is stored. No entry point: the Proposal adapter
/// calls it through the published interface.
/// </summary>
public sealed class TrafficWorkflowsOfDesign(
    IOwnedApis rights,
    IWorkflowContractsGateway contracts,
    IGeneratedDocumentWriterGateway writer,
    IWorkflowTeamInputsGateway team) : IDesignTrafficWorkflows
{
    private const string Traffic = "traffic";

    public PublishedTrafficWorkflows TrafficWorkflowsOf(TeamSpaceId teamSpaceId, PublishedContractDocument contract, PublishedCorrelation correlation) =>
        Published(Compose(
            teamSpaceId,
            new ContractDocument(contract.Name, contract.Content),
            new CorrelationView(correlation.Header, correlation.TraceFallback)));

    public async ValueTask<PublishedTrafficWorkflows> TrafficWorkflowsOfAsync(
        TeamSpaceId teamSpaceId, PublishedContractDocument contract, PublishedCorrelation correlation, CancellationToken cancellationToken) =>
        Published(await ComposeAsync(
            teamSpaceId,
            new ContractDocument(contract.Name, contract.Content),
            new CorrelationView(correlation.Header, correlation.TraceFallback),
            cancellationToken));

    private TrafficWorkflows Compose(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation)
    {
        rights.RequireChangeOf(teamSpaceId, contract);
        var rule = new CorrelationRule(CorrelationHeader.Of(correlation.Header), TraceFallbackExtensions.Of(correlation.TraceFallback));
        var contractModel = contracts.Read(contract);
        var exchanges = team.Exchanges(teamSpaceId);
        var declaredLinks = team.DeclaredLinks(teamSpaceId);
        var composition = Composition.Of(rule, contractModel, exchanges, declaredLinks);
        return View(composition, journey => writer.Write(WorkflowDocument.Of(journey.Workflow, contractModel.Source, WorkflowMark.Journey(journey.Journey, rule)).Mapping));
    }

    private async ValueTask<TrafficWorkflows> ComposeAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation, CancellationToken cancellationToken)
    {
        await rights.RequireChangeOfAsync(teamSpaceId, contract, cancellationToken);
        var rule = new CorrelationRule(CorrelationHeader.Of(correlation.Header), TraceFallbackExtensions.Of(correlation.TraceFallback));
        var contractModel = await contracts.ReadAsync(contract, cancellationToken);
        var exchanges = await team.ExchangesAsync(teamSpaceId, cancellationToken);
        var declaredLinks = await team.DeclaredLinksAsync(teamSpaceId, cancellationToken);
        var composition = Composition.Of(rule, contractModel, exchanges, declaredLinks);
        var written = new Dictionary<JourneyWorkflow, string>(ReferenceEqualityComparer.Instance);
        foreach (var journey in composition.Journeys.Where(journey => journey.Workflow.Built()))
        {
            written[journey] = await writer.WriteAsync(WorkflowDocument.Of(journey.Workflow, contractModel.Source, WorkflowMark.Journey(journey.Journey, rule)).Mapping, cancellationToken);
        }

        return View(composition, journey => written[journey]);
    }

    private static TrafficWorkflows View(Composition composition, Func<JourneyWorkflow, string> document) =>
        new(
            composition.Journeys.Select(journey => View(journey, composition, document)).ToValueList(),
            composition.Found.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count)).ToValueList());

    /// <summary>What the inputs compose, before any view: the journeys the traffic correlates and their workflows.</summary>
    private sealed record Composition(CorrelationRule Rule, WorkflowContract Contract, Journeys Found, IReadOnlyList<JourneyWorkflow> Journeys)
    {
        public static Composition Of(CorrelationRule rule, WorkflowContract contract, IReadOnlyList<ObservedExchange> exchanges, TeamLinks declaredLinks)
        {
            var journeys = JourneyFinder.Find(
                contract.Operations,
                rule,
                [.. exchanges.Where(exchange => exchange.Status / 100 == 2).Select(exchange => Call(exchange, rule))]);
            var linked = new LinkedContract(
                contract,
                TeamDeclaredLinks.Of(declaredLinks, contract).And(WorkflowLinkSources.Deduced(contract, exchanges).AsProducerLinks()));
            return new Composition(rule, contract, journeys, WorkflowComposer.Compose(journeys, linked));
        }
    }

    private static CorrelatedCall Call(ObservedExchange exchange, CorrelationRule rule)
    {
        var header = rule.Header.Name;
        return new CorrelatedCall(
            new CallTarget(exchange.Method, exchange.Path),
            new CallMarks(exchange.RequestHeaders.GetValueOrDefault(header) ?? exchange.ResponseHeaders.GetValueOrDefault(header), exchange.TraceId));
    }

    private static TrafficWorkflows.TrafficWorkflowView View(JourneyWorkflow journey, Composition composition, Func<JourneyWorkflow, string> document)
    {
        var proposed = journey.Journey.Proposed.Tally;
        return new TrafficWorkflows.TrafficWorkflowView(
            WorkflowViews.View(
                journey.Workflow,
                journey.Workflow.Heading.Id.Value,
                string.Empty,
                () => document(journey),
                Traffic),
            new TrafficWorkflows.JourneyView(
                WorkflowMark.Correlation(journey.Journey, composition.Rule),
                journey.Journey.NeedsReview(),
                proposed.Sessions(),
                proposed.Trace,
                journey.Journey.Variants.Variants.Select(Variant).ToValueList()));
    }

    private static TrafficWorkflows.VariantView Variant(ObservedSequence sequence) =>
        new(sequence.Steps.Operations.Select(operation => operation.Value).ToValueList(), sequence.Tally.Sessions(), sequence.Tally.Trace);

    private static PublishedTrafficWorkflows Published(TrafficWorkflows workflows) => new(
        workflows.Workflows.Select(PublishedView).ToValueList(),
        workflows.Unread.Select(PublishedWorkflowViews.Unread).ToValueList());

    private static PublishedTrafficWorkflows.TrafficWorkflowView PublishedView(TrafficWorkflows.TrafficWorkflowView view) => new(
        PublishedWorkflowViews.Workflow(view.Workflow),
        new PublishedTrafficWorkflows.JourneyView(
            view.Journey.Correlation,
            view.Journey.Review,
            view.Journey.Sessions,
            view.Journey.TraceSessions,
            view.Journey.Variants.Select(variant => new PublishedTrafficWorkflows.VariantView(variant.Operations, variant.Sessions, variant.TraceSessions)).ToValueList()));
}
