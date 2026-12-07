using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Handles <see cref="ComposeTrafficWorkflowsQuery"/> (E3.1, E3.2, E3.4, §14 H9): the API ownership rule first, then the
/// correlation the person chose (<see cref="CorrelationHeaderInvalidException"/>), what the contract offers a workflow and
/// the <c>2xx</c> exchanges the team space keeps, each read as a call and what correlates it: the value of the correlation
/// header in its request, else in its response, and its trace id. The domain finds the journeys
/// (<see cref="JourneyFinder"/>) and grounds the proposed sequence of each as a scenario's steps, its links from the
/// contract, the team and the <c>Location</c> header; the writer writes the document of each built one. No value of the
/// traffic leaves: only operations, names and counts (§11 Données). Nothing is stored.
/// </summary>
public sealed class ComposeTrafficWorkflowsUseCase
{
    private const string Traffic = "traffic";

    private readonly ApiChangeRights rights;
    private readonly IWorkflowContractsGateway contracts;
    private readonly IGeneratedDocumentWriterGateway writer;
    private readonly TeamDeclaredLinks declaredLinks;
    private readonly ListObservedExchangesUseCase observedExchanges;

    public ComposeTrafficWorkflowsUseCase(
        ApiChangeRights rights,
        IWorkflowContractsGateway contracts,
        IGeneratedDocumentWriterGateway writer,
        RetrieveTeamLinksUseCase teamLinks,
        ListObservedExchangesUseCase observedExchanges)
    {
        this.rights = rights;
        this.contracts = contracts;
        this.writer = writer;
        declaredLinks = new TeamDeclaredLinks(teamLinks);
        this.observedExchanges = observedExchanges;
    }

    public TrafficWorkflows Compose(ComposeTrafficWorkflowsQuery query)
    {
        rights.RequireChangeOf(query.TeamSpaceId, query.Contract);
        var rule = new CorrelationRule(CorrelationHeader.Of(query.Correlation.Header), TraceFallbackExtensions.Of(query.Correlation.TraceFallback));
        var contract = contracts.Read(query.Contract);
        var exchanges = observedExchanges.List(query.TeamSpaceId);
        var journeys = JourneyFinder.Find(
            contract.Operations,
            rule,
            [.. exchanges.Where(exchange => exchange.Status / 100 == 2).Select(exchange => Call(exchange, rule))]);
        var linked = new LinkedContract(
            contract,
            declaredLinks.Of(query.TeamSpaceId, contract).And(WorkflowLinkSources.Deduced(contract, exchanges).AsProducerLinks()));
        return new TrafficWorkflows(
            WorkflowComposer.Compose(journeys, linked).Select(journey => View(journey, rule, contract)).ToValueList(),
            journeys.Omissions.Omissions.Select(omission => new ScenarioWorkflows.UnreadView(omission.Kind, omission.Count)).ToValueList());
    }

    private static CorrelatedCall Call(ObservedExchange exchange, CorrelationRule rule)
    {
        var header = rule.Header.Name;
        return new CorrelatedCall(
            new CallTarget(exchange.Method, exchange.Path),
            new CallMarks(exchange.RequestHeaders.GetValueOrDefault(header) ?? exchange.ResponseHeaders.GetValueOrDefault(header), exchange.TraceId));
    }

    private TrafficWorkflows.TrafficWorkflowView View(JourneyWorkflow journey, CorrelationRule rule, WorkflowContract contract)
    {
        var proposed = journey.Journey.Proposed.Tally;
        return new TrafficWorkflows.TrafficWorkflowView(
            WorkflowViews.View(
                journey.Workflow,
                journey.Workflow.Heading.Id.Value,
                string.Empty,
                () => writer.Write(WorkflowDocument.Of(journey.Workflow, contract.Source, WorkflowMark.Journey(journey.Journey, rule)).Mapping),
                Traffic),
            new TrafficWorkflows.JourneyView(
                WorkflowMark.Correlation(journey.Journey, rule),
                journey.Journey.NeedsReview(),
                proposed.Sessions(),
                proposed.Trace,
                journey.Journey.Variants.Variants.Select(Variant).ToValueList()));
    }

    private static TrafficWorkflows.VariantView Variant(ObservedSequence sequence) =>
        new(sequence.Steps.Operations.Select(operation => operation.Value).ToValueList(), sequence.Tally.Sessions(), sequence.Tally.Trace);
}
