using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The workflow of a journey (E3.1, E3.3): its proposed sequence grounded as a scenario's steps, its id and title from
/// the operations, at most 20 steps, and its document marked with what correlates it, never a value of the traffic (§11
/// Données). Port of JourneyWorkflowTest.java.
/// </summary>
public sealed class JourneyWorkflowTests
{
    private static readonly WorkflowSource Source = new("order-api", "../order-api-1.3.yaml");
    private static readonly CorrelationRule Rule = new(CorrelationHeader.Of("x-tenant-journey"), TraceFallback.On);

    [Fact]
    public void TheProposedSequenceIsGroundedItsIdAndTitleFromItsOperations()
    {
        var journey = Single(Journeys(Journey(CorrelationSource.Header, "POST /orders", "GET /orders/{id}")));

        var workflow = journey.Workflow;
        Assert.True(workflow.Built());
        Assert.Equal(["traffic-createorder", "createOrder → GET /orders/{id}"], [workflow.Heading.Id.Value, workflow.Heading.Title.Name]);
        Assert.Equal(["POST /orders", "GET /orders/{id}"], workflow.Steps.Steps.Select(step => step.Heading.Text));
        var document = Flat(WorkflowDocument.Of(workflow, Source, WorkflowMark.Journey(journey.Journey, Rule)));
        Assert.True(document.Contains("x-foundry-correlation=x-tenant-journey", StringComparison.Ordinal), document);
        Assert.False(document.Contains("x-foundry-scenario", StringComparison.Ordinal), document);
    }

    [Fact]
    public void AJourneyOnlyTraceIdCorrelatesIsMarkedTraceId()
    {
        var journey = Journey(CorrelationSource.Trace, "POST /orders", "GET /orders/{id}");

        Assert.Equal(new WorkflowMark("x-foundry-correlation", "trace_id"), WorkflowMark.Journey(journey, Rule));
    }

    [Fact]
    public void TwoJourneysOfOneIdAreTellApartAndAnOperationWithoutIdentifierNamesThemByItsKey()
    {
        var workflows = WorkflowComposer.Compose(
            Journeys(
                Journey(CorrelationSource.Header, "GET /orders/{id}", "POST /orders"),
                Journey(CorrelationSource.Header, "GET /orders/{id}", "GET /orders/{id}")),
            new LinkedContract(Contract(), ProducerLinks.None()));

        Assert.Equal(
            ["traffic-get-orders-id", "traffic-get-orders-id-2"],
            workflows.Select(workflow => workflow.Workflow.Heading.Id.Value));
    }

    [Fact]
    public void ASequenceOfMoreThanTwentyStepsIsFlaggedAndNotBuilt()
    {
        var steps = Enumerable.Range(0, WorkflowComposer.MostSteps + 1)
            .Select(index => index % 2 == 0 ? "POST /orders" : "GET /orders/{id}").ToArray();

        var workflow = Single(Journeys(Journey(CorrelationSource.Header, steps))).Workflow;

        Assert.False(workflow.Built());
        Assert.Equal(WorkflowComposer.MostSteps + 1, workflow.Steps.Steps.Count);
        Assert.Equal(
            new FlaggedStep(StepFlag.TooManySteps, (WorkflowComposer.MostSteps + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)),
            workflow.Steps.Steps[^1].Verdict);
    }

    private static JourneyWorkflow Single(Journeys journeys)
    {
        var workflows = WorkflowComposer.Compose(journeys, new LinkedContract(Contract(), ProducerLinks.None()));
        Assert.Single(workflows);
        return workflows[0];
    }

    private static string Flat(WorkflowDocument document) => string.Join("\n", Flat(string.Empty, document.Mapping));

    private static IEnumerable<string> Flat(string at, IDocumentNode node) =>
        node switch
        {
            DocumentMapping mapping => mapping.Entries.SelectMany(entry => Flat(at + "/" + entry.Key, entry.Value)),
            DocumentSequence sequence => sequence.Elements.SelectMany(element => Flat(at + "[]", element)),
            DocumentText text => [at[(at.LastIndexOf('/') + 1)..] + "=" + text.Value],
            _ => [at + "=" + node],
        };

    private static Journeys Journeys(params Journey[] journeys) => new(journeys, new WorkflowOmissions([]));

    private static Journey Journey(CorrelationSource source, params string[] operations) =>
        new(
            new ObservedSequence(
                new OperationSequence(operations.Select(operation => new OperationKey(operation))),
                source == CorrelationSource.Header ? new SessionTally(3, 0) : new SessionTally(0, 3)),
            new JourneyVariants([]));

    private static WorkflowContract Contract() =>
        new(
            Source,
            new WorkflowOperations(
            [
                Operation(
                    "POST /orders",
                    "createOrder",
                    [],
                    [new ContractLink(new LinkTarget(null, new OperationKey("GET /orders/{id}")), [new LinkParameter("id", "$response.body#/id")])]),
                Operation(
                    "GET /orders/{id}",
                    null,
                    [new DeclaredParameter("id", ParameterPlace.Path)],
                    [new ContractLink(new LinkTarget(null, new OperationKey("GET /orders/{id}")), [new LinkParameter("id", "$response.body#/id")])]),
            ]));

    private static WorkflowOperation Operation(string key, string? identifier, IReadOnlyList<DeclaredParameter> parameters, IReadOnlyList<ContractLink> links) =>
        new(
            new OperationKey(key),
            new OperationFacts(
                new OperationAddress(identifier, new DeclaredParameters([.. parameters])),
                new OperationBehaviour(
                    new OperationAnswer(
                        new SuccessStatus(key.StartsWith("POST", StringComparison.Ordinal) ? 201 : 200),
                        new AnswerTerms(new EnumeratedFields([]), new ContractLinks([.. links]))),
                    new NamedExamples([new NamedExample("lu", new ExampleScalars(new Dictionary<string, string>(), new Dictionary<string, string>()))]))));
}
