using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The composition of Arazzo workflows from Gherkin scenarios (E3.1 to E3.4): each step grounded in the contract or
/// flagged, the links that chain the identifiers, the example chosen coherent with the earlier steps, the bounds on
/// hostile inputs. Port of WorkflowComposerTest.java.
/// </summary>
public sealed partial class WorkflowComposerTests
{
    private const string Feature = "features/order-flow.feature";
    private static readonly WorkflowSource Source = new("order-api", "../order-api-1.3.yaml");

    [Fact]
    public void TheStepsAreGroundedChainedByTheLinksAndTheirExamplesAgree()
    {
        var workflow = Single(Compose(
            [Scenario("Payer une commande", "Claire crée une commande", "Claire paie la commande", "Claire relit la commande au statut PAID")],
            OrderPatterns(),
            OrderApi()));

        Assert.True(workflow.Built());
        Assert.Equal("payer-une-commande", workflow.Heading.Id.Value);
        Assert.Equal("arazzo/payer-une-commande.arazzo.yaml", workflow.Heading.Id.File());
        var steps = Grounded(workflow);
        Assert.Equal(["createOrder", "payOrder", "getOrder"], steps.Select(step => step.Call.Id.Value));
        Assert.Equal(["commande-creee", "paiement-accepte", "commande-payee"], steps.Select(step => step.Call.Example.Example.Name));
        Assert.Equal(["$statusCode == 200", "$response.body#/status == 'PAID'"], steps[2].Wiring.Criteria.Conditions());
        var input = steps[2].Wiring.Inputs.Inputs[0];
        Assert.Equal(
            ["orderId", "createOrder", "orderId", "$response.body#/id"],
            [input.Parameter.Name, input.Output.Producer().Value, input.Output.Name(), input.Output.Expression()]);
        Assert.Equal(["orderId"], workflow.Steps.Outputs(new StepId("createOrder")).Select(output => output.Name()));
        Assert.Empty(workflow.Steps.Outputs(new StepId("getOrder")));
    }

    [Fact]
    public void EachStepTheContractCannotGroundIsFlaggedAndTheWorkflowIsNotBuilt()
    {
        var contract = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                201,
                [Example("commande-creee", [], new Dictionary<string, string> { ["/id"] = "A" })],
                [],
                [Link("getOrder", "orderId", "$response.body#/id")]),
            Operation(
                "GET /orders/{orderId}",
                "getOrder",
                200,
                [Example("lue", new Dictionary<string, string> { ["orderId"] = "B" }, new Dictionary<string, string> { ["/status"] = "PAID" })],
                [new EnumeratedField("status", ["CREATED", "PAID"])],
                []),
            Operation("DELETE /orders/{orderId}", "cancelOrder", 0, [], [], []),
            Operation("GET /payments/{paymentId}", "getPayment", 200, [], [], []),
            Operation("GET /health", "health", 200, [Example("12345678-1234-1234-1234-123456789012", [], [])], [], []));
        var patterns = Patterns(
            ("Claire crée une commande", "POST /orders"),
            ("Claire relit la commande au statut {status}", "GET /orders/{orderId}"),
            ("Claire annule la commande", "DELETE /orders/{orderId}"),
            ("Claire relit le paiement", "GET /payments/{paymentId}"),
            ("Claire sonde", "GET /health"),
            ("Claire expédie", "POST /shipments"));

        var workflow = Single(Compose(
            [Scenario(
                "Tout",
                "Claire crée une commande",
                "Claire relit la commande au statut LIVREE",
                "Claire relit la commande au statut PAID",
                "Claire annule la commande",
                "Claire relit le paiement",
                "Claire sonde",
                "Claire expédie",
                "Claire danse")],
            patterns,
            contract));

        Assert.False(workflow.Built());
        Assert.Equal(
            [
                "",
                "CriterionOutsideContract status",
                "NoCoherentExample GET /orders/{orderId}",
                "NoSuccessResponse DELETE /orders/{orderId}",
                "UnchainedParameter paymentId",
                "NoExample GET /health",
                "NoOperation POST /shipments",
                "NoOperation ",
            ],
            Flags(workflow));
    }

    [Fact]
    public void ALinkFeedsOnlyItsParameterThroughAResponseExpressionAndAnOutputNameKeepsOneExpression()
    {
        var contract = Contract(
            Operation(
                "POST /carts",
                "createCart",
                201,
                [Example("cree", [], new Dictionary<string, string> { ["/id"] = "C1" })],
                [],
                [
                    Link("readCart", "path.cartId", "$response.header.Location"),
                    Link("readItem", "query.cartId", "$response.body#/id"),
                    Link("readItem", "itemId", "$request.body#/item"),
                    Link("readOther", "cartId", "$response.body#/other"),
                ]),
            Operation("GET /carts/{cartId}", "readCart", 200, [Example("lu", new Dictionary<string, string> { ["cartId"] = "C1" }, [])], [], []),
            Operation("GET /items/{itemId}", "readItem", 200, [Example("item", [], [])], [], []),
            Operation("GET /others/{cartId}", "readOther", 200, [Example("autre", [], [])], [], []));
        var patterns = Patterns(
            ("crée", "POST /carts"),
            ("lit", "GET /carts/{cartId}"),
            ("article", "GET /items/{itemId}"),
            ("autre", "GET /others/{cartId}"));

        var workflow = Single(Compose([Scenario("Panier", "crée", "lit", "autre", "article")], patterns, contract));

        Assert.Equal(["", "", "UnchainedParameter cartId", "UnchainedParameter itemId"], Flags(workflow));
        Assert.Equal("$response.header.Location", Grounded(workflow)[1].Wiring.Inputs.Inputs[0].Output.Expression());
    }

    [Fact]
    public void TheSameOperationTwiceGetsItsOwnStepIdAndAnIdentifierArazzoCannotTakeIsReplaced()
    {
        var contract = Contract(
            Operation("GET /ping", "ping", 200, [Example("pong", [], [])], [], []),
            Operation("GET /pong", "pong me!", 200, [Example("ping", [], [])], [], []));

        var workflow = Single(Compose([Scenario("Ping", "ping", "ping", "pong")], Patterns(("ping", "GET /ping"), ("pong", "GET /pong")), contract));

        Assert.Equal(["ping", "ping-2", "step-3"], Grounded(workflow).Select(step => step.Call.Id.Value));
        var document = WorkflowDocument.Of(workflow, Source).Mapping;
        var steps = ((DocumentSequence)((DocumentMapping)((DocumentSequence)document.Entries["workflows"]).Elements[0]).Entries["steps"]).Elements;
        Assert.Equal(new DocumentText("ping"), ((DocumentMapping)steps[1]).Entries["operationId"]);
        Assert.Equal(
            new DocumentText("{$sourceDescriptions.order-api.url}#/paths/~1pong/get"),
            ((DocumentMapping)steps[2]).Entries["operationPath"]);
    }

    [Fact]
    public void WorkflowIdsAreAsciiAndUniqueAndTheTitleFallsBackToTheIdWhenTheNameCannotBeWritten()
    {
        var composed = Compose(
            [
                Scenario("Payer une commande", "ping"),
                Scenario("Payer une commande", "ping"),
                Scenario("日本", "ping"),
                Scenario("Jeton ghp_" + new string('a', 36), "ping"),
                Scenario(new string('x', 121), "ping"),
            ],
            Patterns(("ping", "GET /ping")),
            Contract(Operation("GET /ping", "ping", 200, [Example("pong", [], [])], [], [])));

        Assert.Equal(
            ["payer-une-commande", "payer-une-commande-2", "workflow", "jeton-ghp-" + new string('a', 36), new string('x', 64)],
            composed.Workflows.Select(workflow => workflow.Heading.Id.Value));
        Assert.Equal(
            ["Payer une commande", "日本", "jeton-ghp-" + new string('a', 36), new string('x', 64)],
            composed.Workflows.Skip(1).Select(workflow => Title(WorkflowDocument.Of(workflow, Source))));
    }

    [Fact]
    public void AStepPatternOfTwoHundredCharactersIsReadAndOneMoreIsCounted()
    {
        var patterns = StepPatterns.Of(
            [
                new(new StepPattern(new string('x', 200)), new OperationKey("GET /ping")),
                new(new StepPattern(new string('y', 201)), new OperationKey("GET /ping")),
            ]);

        Assert.Equal((1, 1), (patterns.Patterns.Count, patterns.Unread));
    }

    [Fact]
    public void HostileScenariosStepsAndPatternsAreBoundedAndCounted()
    {
        var mappings = new List<ScenarioMappings.PatternMapping>
        {
            new(new StepPattern("{a}{b}{c}{d}{e}{f} fin"), new OperationKey("GET /ping")),
            new(new StepPattern("{p0} {p1} {p2} {p3} {p4} {p5} {p6}"), new OperationKey("GET /ping")),
            new(new StepPattern(new string('x', 201)), new OperationKey("GET /ping")),
            new(new StepPattern("ping"), new OperationKey("GET /ping")),
        };
        mappings.AddRange(Enumerable.Range(0, 200).Select(index => new ScenarioMappings.PatternMapping(new StepPattern("motif " + index), new OperationKey("GET /ping"))));
        var patterns = StepPatterns.Of(mappings);
        var scenarios = new List<Scenario>
        {
            Scenario("Long", "ping " + new string('y', 290)),
            Scenario("Trop long", new string('z', 301)),
            Scenario("Trop de pas", Enumerable.Repeat("ping", 25).ToArray()),
        };
        scenarios.AddRange(Enumerable.Range(0, 100).Select(index => Scenario("S" + index, "ping")));

        var composed = Compose(
            scenarios,
            patterns,
            Contract(Operation("GET /ping", "ping", 200, [Example("pong", [], [])], [], [])));

        Assert.Equal(WorkflowComposer.MostScenarios, composed.Workflows.Count);
        Assert.Equal(
            [new WorkflowOmission("scenario", 3), new WorkflowOmission("pattern", 6), new WorkflowOmission("match", 1)],
            composed.Omissions.Omissions);
        Assert.Equal(["NoOperation "], Flags(composed.Workflows[0]));
        Assert.Equal(["StepTooLong 300"], Flags(composed.Workflows[1]));
        var tooMany = Flags(composed.Workflows[2]);
        Assert.Equal(21, tooMany.Count);
        Assert.Equal("TooManySteps 25", tooMany[^1]);
        Assert.False(composed.Workflows[2].Built());
        Assert.True(composed.Workflows[3].Built());
    }

    [Fact]
    public void ACapturedValueThatNamesNoEnumeratedFieldIsCountedNotWritten()
    {
        var patterns = Patterns(
            ("Claire crée une commande pour {client}", "POST /orders"),
            ("Claire relit la commande au statut {status} en {devise}", "GET /orders/{orderId}"),
            ("Claire consulte {x}", "GET /inconnue"));

        var composed = Compose(
            [Scenario("Payer une commande", "Claire crée une commande pour <client>", "Claire relit la commande au statut PAID en EUR", "Claire consulte tout")],
            patterns,
            OrderApi());

        Assert.Equal([new WorkflowOmission("capture", 2)], composed.Omissions.Omissions);
        var steps = Grounded(composed.Workflows[0]);
        Assert.Equal(
            [["$statusCode == 201"], ["$statusCode == 200", "$response.body#/status == 'PAID'"]],
            steps.Select(step => step.Wiring.Criteria.Conditions()));
    }

    [Fact]
    public void TheDocumentWritesTheWorkflowWithItsSourceStepsCriteriaInputsAndOutputs()
    {
        var workflow = Single(Compose(
            [Scenario("Payer une commande", "Claire crée une commande", "Claire relit la commande au statut PAID")],
            OrderPatterns(),
            OrderApi()));

        var flat = string.Join("\n", FlatDocument.Lines(WorkflowDocument.Of(workflow, Source).Mapping)) + "\n";

        Assert.Equal(
            """
            arazzo: 1.1.0
            info > title: Payer une commande
            info > version: 1.0.0
            sourceDescriptions[0] > name: order-api
            sourceDescriptions[0] > url: ../order-api-1.3.yaml
            sourceDescriptions[0] > type: openapi
            workflows[0] > workflowId: payer-une-commande
            workflows[0] > x-foundry-scenario: features/order-flow.feature#payer-une-commande
            workflows[0] > steps[0] > stepId: createOrder
            workflows[0] > steps[0] > operationId: createOrder
            workflows[0] > steps[0] > x-foundry-example: commande-creee
            workflows[0] > steps[0] > successCriteria[0] > condition: $statusCode == 201
            workflows[0] > steps[0] > outputs > orderId: $response.body#/id
            workflows[0] > steps[1] > stepId: getOrder
            workflows[0] > steps[1] > operationId: getOrder
            workflows[0] > steps[1] > x-foundry-example: commande-payee
            workflows[0] > steps[1] > parameters[0] > name: orderId
            workflows[0] > steps[1] > parameters[0] > in: path
            workflows[0] > steps[1] > parameters[0] > value: $steps.createOrder.outputs.orderId
            workflows[0] > steps[1] > successCriteria[0] > condition: $statusCode == 200
            workflows[0] > steps[1] > successCriteria[1] > condition: $response.body#/status == 'PAID'

            """,
            flat);
    }

    [Fact]
    public void TheFlagsHaveTheirCodes() =>
        Assert.Equal(
            ["NoOperation", "NoSuccessResponse", "CriterionOutsideContract", "UnchainedParameter", "NoExample", "NoCoherentExample", "StepTooLong", "TooManySteps"],
            Enum.GetValues<StepFlag>().Select(flag => flag.Code()));

    [Fact]
    public void AStepTriesTheContractsLinksThenTheTeamsThenThoseDeducedFromTheLocationHeader()
    {
        var bare = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                201,
                [Example("commande-creee", [], new Dictionary<string, string> { ["/id"] = "ORD-1", ["/ref"] = "ORD-1" })],
                [],
                []),
            Operation(
                "GET /orders/{orderId}",
                "getOrder",
                200,
                [Example("lue", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "PAID" })],
                [new EnumeratedField("status", ["PAID"])],
                []));
        var linked = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                201,
                [Example("commande-creee", [], new Dictionary<string, string> { ["/id"] = "ORD-1", ["/ref"] = "ORD-1" })],
                [],
                [Link("getOrder", "orderId", "$response.body#/id")]),
            bare.Operations.Operations[1]);
        var located = Traced("$response.body#/ref", LinkSource.Location);
        var both = Traced("$response.body#/ref", LinkSource.Location).And(Traced("$response.body#/id", LinkSource.Dictionary));
        var scenarios = new[] { Scenario("Relire", "Claire crée une commande", "Claire relit la commande au statut PAID") };

        Assert.Equal("$response.body#/id contract", Chained(WorkflowComposer.Compose(scenarios, OrderPatterns(), new LinkedContract(linked, both))));
        Assert.Equal("$response.body#/id dictionary", Chained(WorkflowComposer.Compose(scenarios, OrderPatterns(), new LinkedContract(bare, both))));
        var deduced = WorkflowComposer.Compose(scenarios, OrderPatterns(), new LinkedContract(bare, located));
        Assert.Equal("$response.body#/ref location", Chained(deduced));
        Assert.Equal(
            [new StepChain(new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}"))],
            Single(deduced).Steps.Chains(LinkSource.Location));
        Assert.Empty(Single(deduced).Steps.Chains(LinkSource.Dictionary));
        Assert.Equal(LinkSource.Location, Single(deduced).Steps.Outputs(new StepId("createOrder"))[0].Origin());
        Assert.Equal("$response.body#/id contract", Chained(WorkflowComposer.Compose(scenarios, OrderPatterns(), linked)));
        var elsewhere = new ProducerLinks(
            [
                new ProducerLink(
                    new OperationKey("POST /payments"),
                    new TracedLink(Link("getOrder", "orderId", "$response.body#/id"), LinkSource.Dictionary)),
            ]).And(located);
        Assert.Equal(
            "$response.body#/ref location",
            Chained(WorkflowComposer.Compose(scenarios, OrderPatterns(), new LinkedContract(bare, elsewhere))));
    }

    [Fact]
    public void OnlyTheDeducedLinksABuiltWorkflowChainsThroughTheLocationAreProposed()
    {
        var bare = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                201,
                [Example("commande-creee", [], new Dictionary<string, string> { ["/id"] = "ORD-1" })],
                [],
                []),
            Operation(
                "GET /orders/{orderId}",
                "getOrder",
                200,
                [Example("lue", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "PAID" })],
                [new EnumeratedField("status", ["PAID"])],
                []),
            Operation("GET /carts/{cartId}", "getCart", 200, [], [], []));
        var order = Deduced("GET /orders/{orderId}");
        var deduced = new DeducedLinks([order, Deduced("GET /carts/{cartId}")]);
        var scenarios = new[] { Scenario("Relire", "Claire crée une commande", "Claire relit la commande au statut PAID") };

        var composed = WorkflowComposer.Compose(scenarios, OrderPatterns(), new LinkedContract(bare, deduced.AsProducerLinks()));
        var declared = WorkflowComposer.Compose(
            scenarios,
            OrderPatterns(),
            new LinkedContract(bare, new ProducerLinks([new ProducerLink(order.Link.Operation, new TracedLink(order.Link.Link.Link, LinkSource.Dictionary))])));
        var unbuilt = WorkflowComposer.Compose(
            [Scenario("Relire", "Claire crée une commande", "Claire relit la commande au statut PAID", "Claire danse")],
            OrderPatterns(),
            new LinkedContract(bare, deduced.AsProducerLinks()));

        Assert.Equal([order], deduced.ChainedIn(composed.Workflows));
        Assert.Empty(deduced.ChainedIn(declared.Workflows));
        Assert.Empty(deduced.ChainedIn(unbuilt.Workflows));
        Assert.Empty(
            new DeducedLinks(
                [
                    new DeducedLink(
                        new ProducerLink(
                            order.Link.Operation,
                            new TracedLink(
                                new ContractLink(new LinkTarget("getOrder", null), [new LinkParameter("orderId", "$response.body#/id")]),
                                LinkSource.Location)),
                        1),
                ]).ChainedIn(composed.Workflows));
    }

    private static DeducedLink Deduced(string target) =>
        new(
            new ProducerLink(
                new OperationKey("POST /orders"),
                new TracedLink(
                    new ContractLink(
                        new LinkTarget(null, new OperationKey(target)),
                        [new LinkParameter(target.Contains("cart", StringComparison.Ordinal) ? "cartId" : "orderId", "$response.body#/id")]),
                    LinkSource.Location)),
            3);

    private static ProducerLinks Traced(string expression, LinkSource origin) =>
        new(
            [
                new ProducerLink(
                    new OperationKey("POST /orders"),
                    new TracedLink(
                        new ContractLink(
                            new LinkTarget(null, new OperationKey("GET /orders/{orderId}")),
                            [new LinkParameter("orderId", expression)]),
                        origin)),
            ]);

    private static string Chained(ComposedWorkflows composed)
    {
        var input = Grounded(Single(composed))[1].Wiring.Inputs.Inputs[0];
        return input.Output.Expression() + " " + input.Output.Origin().Code();
    }

    private static ComposedWorkflows Compose(IReadOnlyList<Scenario> scenarios, StepPatterns patterns, WorkflowContract contract) =>
        WorkflowComposer.Compose(scenarios, patterns, contract);

    private static string Title(WorkflowDocument document) =>
        ((DocumentText)((DocumentMapping)document.Mapping.Entries["info"]).Entries["title"]).Value;

    private static ScenarioWorkflow Single(ComposedWorkflows composed)
    {
        Assert.Single(composed.Workflows);
        return composed.Workflows[0];
    }

    private static List<GroundedStep> Grounded(ScenarioWorkflow workflow) =>
        workflow.Steps.Steps.Select(step => step.Verdict).OfType<GroundedStep>().ToList();

    private static List<string> Flags(ScenarioWorkflow workflow) =>
        workflow.Steps.Steps.Select(step => step.Verdict)
            .Select(verdict => verdict is FlaggedStep flagged ? flagged.Flag.Code() + " " + flagged.Detail : string.Empty)
            .ToList();

    private static Scenario Scenario(string name, params string[] steps) =>
        Foundry.Domain.Design.Scenario.Of(Feature, name, [], steps, ScenarioRows.None());

    private static StepPatterns OrderPatterns() =>
        Patterns(
            ("Claire crée une commande", "POST /orders"),
            ("Claire paie la commande", "POST /orders/{orderId}/payments"),
            ("Claire relit la commande au statut {status}", "GET /orders/{orderId}"));

    private static StepPatterns Patterns(params (string Pattern, string Operation)[] patterns) =>
        StepPatterns.Of(
            [.. patterns.Select(entry => new ScenarioMappings.PatternMapping(new StepPattern(entry.Pattern), new OperationKey(entry.Operation)))]);

    private static WorkflowContract OrderApi() =>
        Contract(
            Operation(
                "POST /orders",
                "createOrder",
                201,
                [Example("commande-creee", [], new Dictionary<string, string> { ["/id"] = "ORD-104233", ["/status"] = "CREATED" })],
                [],
                [Link("payOrder", "orderId", "$response.body#/id"), Link("getOrder", "orderId", "$response.body#/id")]),
            Operation(
                "POST /orders/{orderId}/payments",
                "payOrder",
                201,
                [
                    Example("paiement-refuse", new Dictionary<string, string> { ["orderId"] = "ORD-000001" }, new Dictionary<string, string> { ["/id"] = "PAY-1" }),
                    Example("paiement-accepte", new Dictionary<string, string> { ["orderId"] = "ORD-104233" }, new Dictionary<string, string> { ["/id"] = "PAY-5531" }),
                ],
                [],
                []),
            Operation(
                "GET /orders/{orderId}",
                "getOrder",
                200,
                [
                    Example("password=hunter2-hunter2", new Dictionary<string, string> { ["orderId"] = "ORD-104233" }, new Dictionary<string, string> { ["/status"] = "PAID" }),
                    Example("commande-en-attente", new Dictionary<string, string> { ["orderId"] = "ORD-104233" }, new Dictionary<string, string> { ["/status"] = "CREATED" }),
                    Example("autre-commande", new Dictionary<string, string> { ["orderId"] = "ORD-999999" }, new Dictionary<string, string> { ["/status"] = "PAID" }),
                    Example("commande-payee", new Dictionary<string, string> { ["orderId"] = "ORD-104233" }, new Dictionary<string, string> { ["/status"] = "PAID" }),
                ],
                [new EnumeratedField("status", ["CREATED", "PAID", "CANCELLED"])],
                []));

    private static WorkflowContract Contract(params WorkflowOperation[] operations) => new(Source, new WorkflowOperations([.. operations]));

    private static WorkflowOperation Operation(
        string key,
        string identifier,
        int status,
        IReadOnlyList<NamedExample> examples,
        IReadOnlyList<EnumeratedField> fields,
        IReadOnlyList<ContractLink> links) =>
        new(
            new OperationKey(key),
            new OperationFacts(
                new OperationAddress(
                    identifier,
                    new DeclaredParameters([.. PathParameter().Matches(key).Select(match => new DeclaredParameter(match.Groups[1].Value, ParameterPlace.Path))])),
                new OperationBehaviour(
                    new OperationAnswer(status > 0 ? new SuccessStatus(status) : null, new AnswerTerms(new EnumeratedFields([.. fields]), new ContractLinks([.. links]))),
                    new NamedExamples([.. examples]))));

    private static NamedExample Example(string name, IEnumerable<KeyValuePair<string, string>> parameters, IEnumerable<KeyValuePair<string, string>> body) =>
        new(name, new ExampleScalars(Sorted(parameters), Sorted(body)));

    private static Dictionary<string, string> Sorted(IEnumerable<KeyValuePair<string, string>> values) =>
        values.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToDictionary(pair => pair.Key, pair => pair.Value);

    private static ContractLink Link(string target, string parameter, string expression) =>
        new(new LinkTarget(target, null), [new LinkParameter(parameter, expression)]);

    [GeneratedRegex("\\{([^}]+)}")]
    private static partial Regex PathParameter();
}
