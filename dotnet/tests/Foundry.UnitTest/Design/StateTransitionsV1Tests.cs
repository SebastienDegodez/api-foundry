using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.Design.LifecycleContracts;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The lifecycles <c>state.transitions v1</c> reads in a contract (E3.5, §8): their state field, their starts, the
/// transitions the examples describe along the links, and the bounds on hostile contracts. Port of StateTransitionsV1Test.java.
/// </summary>
public sealed class StateTransitionsV1Tests
{
    private static readonly Dictionary<string, string> NoParameters = [];
    private static readonly string[] StateFieldNames = ["status", "orderStatus", "order_state", "STATE", "statusCode", "name"];

    [Fact]
    public void TheExamplesDescribeTheTransitionsAlongTheLinks()
    {
        var lifecycles = StateTransitionsV1.Lifecycles(Linked(Orders()));

        var lifecycle = lifecycles.Items[0];
        Assert.Single(lifecycles.Items);
        Assert.Equal("status", lifecycle.Field.Name);
        Assert.Equal(["PENDING", "PAID", "SHIPPED", "CANCELLED"], lifecycle.Field.States);
        Assert.Equal([new LifecycleStart("PENDING", Orders().Operations.Operations[0])], lifecycle.Graph.Starts.Starts);
        Assert.Equal([Transition("PENDING", "PAID"), Transition("PAID", "SHIPPED")], lifecycle.Graph.Transitions.Pairs());
        Assert.Equal(
            ["POST /orders/{orderId}/payments", "POST /orders/{orderId}/shipment"],
            lifecycle.Graph.Transitions.Transitions.Select(described => described.Operation.Key.Value));
        Assert.Empty(lifecycles.Omissions.Omissions);
    }

    [Fact]
    public void TheTeamsLinksDescribeTransitionsTooAfterTheContracts()
    {
        var contract = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                [Status],
                [Example("creee", NoParameters, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })]),
            Operation(
                "POST /orders/{orderId}/payments",
                "payOrder",
                [Status],
                [Example("payee", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "PAID" })]));
        var team = new ProducerLinks([
            new ProducerLink(new OperationKey("POST /orders"), new TracedLink(Link("payOrder", "path.orderId", "$response.body#/id"), LinkSource.Dictionary)),
        ]);

        Assert.Equal(
            [Transition("PENDING", "PAID")],
            StateTransitionsV1.Lifecycles(new LinkedContract(contract, team)).Items[0].Graph.Transitions.Pairs());
        Assert.Empty(StateTransitionsV1.Lifecycles(Linked(contract)).Items[0].Graph.Transitions.Pairs());
    }

    [Fact]
    public void NothingIsDescribedWithoutAgreeingExamplesOrAChangeOfState()
    {
        Assert.Empty(Pairs(Target("ORD-2", "PAID"), "$response.body#/id"));
        Assert.Empty(Pairs(Target("ORD-1", "PENDING"), "$response.body#/id"));
        Assert.Empty(Pairs(Target("ORD-1", "LOST"), "$response.body#/id"));
        Assert.Empty(Pairs(Target("ORD-1", "PAID"), "$response.header.Location"));
        Assert.Empty(Pairs(Target("ORD-1", "PAID"), "$response.body#/missing"));
        Assert.Equal([Transition("PENDING", "PAID")], Pairs(Target("ORD-1", "PAID"), "$response.body#/id"));
    }

    [Fact]
    public void AReadIsNeitherAStartNorATransitionAndAnOperationWithAPathParameterIsNoStart()
    {
        var contract = Contract(
            Operation(
                "GET /orders",
                "listOrders",
                [Status],
                [Example("liste", NoParameters, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })],
                Link("readOrder", "orderId", "$response.body#/id")),
            Operation(
                "GET /orders/{orderId}",
                "readOrder",
                [Status],
                [Example("lue", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "PAID" })]),
            Operation(
                "PUT /orders/{orderId}",
                "putOrder",
                [Status],
                [Example("remplacee", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "SHIPPED" })]));

        var graph = StateTransitionsV1.Lifecycles(Linked(contract)).Items[0].Graph;

        Assert.Empty(graph.Starts.Starts);
        Assert.Empty(graph.Transitions.Pairs());
    }

    [Fact]
    public void TheFirstExampleOfEachStartStateWins()
    {
        var contract = Contract(Operation(
            "POST /orders",
            "createOrder",
            [Status],
            [
                Example("une", NoParameters, new Dictionary<string, string> { ["/status"] = "PENDING" }),
                Example("deux", NoParameters, new Dictionary<string, string> { ["/status"] = "PENDING" }),
                Example("inconnue", NoParameters, new Dictionary<string, string> { ["/status"] = "LOST" }),
                Example("payee", NoParameters, new Dictionary<string, string> { ["/status"] = "PAID" }),
            ]));

        Assert.Equal(
            ["PENDING", "PAID"],
            StateTransitionsV1.Lifecycles(Linked(contract)).Items[0].Graph.Starts.Starts.Select(start => start.State));
    }

    [Fact]
    public void OnlyAnEnumeratedFieldNamedLikeAStateMakesALifecycleAtMostFive()
    {
        var fields = Enumerable.Range(0, 7).Select(index => new EnumeratedField("step" + index + "Status", ["A", "B"])).ToList();
        var contract = Contract(
            Operation(
                "POST /a",
                "a",
                [new EnumeratedField("currency", ["EUR"]), new EnumeratedField("statusCode", ["OK"]), new EnumeratedField("State", ["X"])],
                []),
            Operation("POST /b", "b", fields, []));

        var lifecycles = StateTransitionsV1.Lifecycles(Linked(contract));

        Assert.Equal(
            ["State", "step0Status", "step1Status", "step2Status", "step3Status"],
            lifecycles.Items.Select(lifecycle => lifecycle.Field.Name));
        Assert.Equal([new WorkflowOmission("lifecycle", 3)], lifecycles.Omissions.Omissions);
    }

    [Fact]
    public void AtMostFiftyOperationsALifecycle()
    {
        var operations = Enumerable.Range(0, 51)
            .Select(index => Operation(
                "POST /o" + index,
                "o" + index,
                [Status],
                [Example("e", NoParameters, new Dictionary<string, string> { ["/status"] = index < 50 ? "PENDING" : "PAID" })]))
            .ToArray();

        Assert.Equal(
            ["PENDING"],
            StateTransitionsV1.Lifecycles(Linked(Contract(operations))).Items[0].Graph.Starts.Starts.Select(start => start.State));
    }

    [Fact]
    public void AtMostTenThousandPairsOfExamplesALifecycle()
    {
        Assert.Empty(PairOmissions(100));
        Assert.Equal([new WorkflowOmission("pair", 1)], PairOmissions(101));
    }

    [Fact]
    public void APairPastTheBoundIsNotComparedAndEveryBodyParameterOfTheLinkMustAgree()
    {
        var producers = Enumerable.Range(0, 101)
            .Select(index => Example(
                "c" + index,
                NoParameters,
                new Dictionary<string, string> { ["/id"] = index == 100 ? "ORD-1" : "X" + index, ["/status"] = "PENDING" }))
            .ToList();
        var bounded = Contract(
            Operation("POST /orders", "createOrder", [Status], producers, Link("payOrder", "orderId", "$response.body#/id")),
            Operation(
                "POST /orders/{orderId}/payments",
                "payOrder",
                [Status],
                [.. Enumerable.Range(0, 100).Select(index => Example("p" + index, new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "PAID" }))]));
        Assert.Empty(StateTransitionsV1.Lifecycles(Linked(bounded)).Items[0].Graph.Transitions.Pairs());

        var twoParameters = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                [Status],
                [Example("creee", NoParameters, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/shop"] = "S1", ["/status"] = "PENDING" })],
                new ContractLink(
                    new LinkTarget("payOrder", null),
                    [new LinkParameter("orderId", "$response.body#/id"), new LinkParameter("shop", "$response.body#/shop")])),
            Operation(
                "POST /orders/{orderId}/payments",
                "payOrder",
                [Status],
                [Example("payee", new Dictionary<string, string> { ["orderId"] = "ORD-1", ["shop"] = "S2" }, new Dictionary<string, string> { ["/status"] = "PAID" })]));
        Assert.Empty(StateTransitionsV1.Lifecycles(Linked(twoParameters)).Items[0].Graph.Transitions.Pairs());
    }

    [Fact]
    public void AQueryParameterDoesNotStopACreationAndAnOperationWithoutTheFieldIsNoStart()
    {
        var withQuery = new WorkflowOperation(
            new OperationKey("POST /orders"),
            new OperationFacts(
                new OperationAddress("createOrder", new DeclaredParameters([new DeclaredParameter("dryRun", ParameterPlace.Query)])),
                new OperationBehaviour(
                    new OperationAnswer(new SuccessStatus(201), new AnswerTerms(new EnumeratedFields([Status]), new ContractLinks([]))),
                    new NamedExamples([Example("creee", NoParameters, new Dictionary<string, string> { ["/status"] = "PENDING" })]))));
        var contract = Contract(
            withQuery,
            Operation("POST /carts", "createCart", [], [Example("panier", NoParameters, new Dictionary<string, string> { ["/status"] = "PAID" })]));

        Assert.Equal(
            ["PENDING"],
            StateTransitionsV1.Lifecycles(Linked(contract)).Items[0].Graph.Starts.Starts.Select(start => start.State));
    }

    [Fact]
    public async Task TheComparisonStopsAtTheBoundEvenWhenEveryOperationSharesItsIdentifier()
    {
        var examples = Enumerable.Range(0, 1_000)
            .Select(index => Example("e" + index, new Dictionary<string, string> { ["orderId"] = "Y" }, new Dictionary<string, string> { ["/id"] = "X" + index }))
            .ToList();
        var operations = Enumerable.Range(0, 50)
            .Select(index => Operation("POST /orders/{orderId}/o" + index, "same", [Status], examples, Link("same", "orderId", "$response.body#/id")))
            .ToArray();

        var lifecycles = await Task.Run(() => StateTransitionsV1.Lifecycles(Linked(Contract(operations))), TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal([new WorkflowOmission("pair", 1)], lifecycles.Omissions.Omissions);
    }

    [Fact]
    public void AStateFieldIsNamedStatusOrStateOrEndsWithIt()
    {
        Assert.Equal(
            [true, true, true, true, false, false],
            StateFieldNames.Select(StateField.Names));
        Assert.Null(new StateField(Status).StateOf(Example("x", NoParameters, new Dictionary<string, string> { ["/state"] = "PAID" })));
    }

    private static IReadOnlyList<WorkflowOmission> PairOmissions(int producerExamples)
    {
        var contract = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                [Status],
                [.. Enumerable.Range(0, producerExamples).Select(index => Example("c" + index, NoParameters, new Dictionary<string, string> { ["/id"] = "X" + index }))],
                Link("payOrder", "orderId", "$response.body#/id")),
            Operation(
                "POST /orders/{orderId}/payments",
                "payOrder",
                [Status],
                [.. Enumerable.Range(0, 100).Select(index => Example("p" + index, new Dictionary<string, string> { ["orderId"] = "Y" }, NoParameters))]));
        return StateTransitionsV1.Lifecycles(Linked(contract)).Omissions.Omissions;
    }

    private static IReadOnlyList<StateTransition> Pairs(NamedExample target, string expression)
    {
        var contract = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                [Status],
                [Example("creee", NoParameters, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })],
                Link("payOrder", "orderId", expression)),
            Operation("POST /orders/{orderId}/payments", "payOrder", [Status], [target]));
        return StateTransitionsV1.Lifecycles(Linked(contract)).Items[0].Graph.Transitions.Pairs();
    }

    private static NamedExample Target(string order, string state) =>
        Example("cible", new Dictionary<string, string> { ["orderId"] = order }, new Dictionary<string, string> { ["/status"] = state });
}
