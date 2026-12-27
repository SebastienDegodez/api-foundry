using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.Design.LifecycleContracts;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The examples of the steps of an existing Arazzo (E3.8, E3.4): each step on the operation it names, the identifier of
/// an earlier step's example propagated to its parameter, an accepted example reused, else one designed, and the steps no
/// example can be given flagged.
/// </summary>
public sealed class ArazzoExampleDesignerTests
{
    private const string CreateOrder = "POST /orders";
    private const string GetOrder = "GET /orders/{orderId}";
    private const string FromCreate = "$steps.create.outputs.orderId";
    private const string Paid = "$response.body#/status == 'PAID'";

    private static readonly MediaType Json = new("application/json");

    private static readonly ValueResolution Resolution = ValueResolution.Of(
        new Seed("4211"),
        ExamplesMode.Complete,
        ValueLanguage.French,
        new SeededDrawSource());

    private static readonly EnumeratedField StatusField = new("status", ["CREATED", "PAID"]);
    private static readonly string[] IdentifierKeys =
    [
        "GET /orders/{orderId}",
        "GET /orders/{order_id}",
        "GET /orders/{order-id}",
        "GET /orders/{paid}",
        "GET /grid/{grid}",
        "POST /orders/{orderId}/payments",
    ];

    private static readonly WrittenSource OrderApi = new("order-api", "../order-api-2.0.yaml");

    [Fact]
    public void TheIdentifierTheCreationAnswersIsTheOneTheReadTakesInItsNewExample()
    {
        var completed = Complete(Orders(), CreateThenRead(Paid));

        var create = Given(completed, 0);
        Assert.Equal("creee", create.Chosen.Example.Name);
        Assert.Equal(ExampleReuse.Reused, create.Provenance.Reuse);
        var read = Given(completed, 1);
        Assert.Equal([new PropagatedValue("orderId", new PropagatedSource(FromCreate, "ORD-1"))], read.Provenance.Values);
        Assert.Equal(ExampleReuse.Designed, read.Provenance.Reuse);
        Assert.Equal("arazzo place read", read.Chosen.Example.Name);
        var designed = completed.Designed.Stream().First();
        Assert.Equal(Technique.Arazzo, designed.Technique());
        Assert.Equal(new OperationKey(GetOrder), designed.Operation());
        Assert.Equal(Map("orderId", "ORD-1"), Sorted(read.Chosen.Example.Scalars.Parameters));
        Assert.Equal("PAID", read.Chosen.Example.Scalars.Body["/status"]);
        Assert.Equal("ORD-1", read.Chosen.Example.Scalars.Body["/id"]);
        var propagated = completed.Designed.Stream().First();
        Assert.Equal(
            ["arazzo " + FromCreate, "arazzo " + FromCreate],
            [Origin(propagated, "request.parameters.orderId"), Origin(propagated, "response.body.id")]);
        Assert.Equal(
            ["arazzo " + FromCreate, "arazzo " + Paid],
            designed.Values().Values.Select(trace => trace.Origin().Source).Where(source => source.StartsWith("arazzo", StringComparison.Ordinal)).Distinct());
    }

    [Fact]
    public void AnAcceptedExampleThatHoldsTheIdentifierAndTheCriteriaIsReusedNotDesigned()
    {
        var contract = Contract(
            Creation(),
            Operation(
                GetOrder,
                "getOrder",
                [StatusField],
                [
                    Example("autre", Map("orderId", "ORD-9"), Map("/id", "ORD-9", "/status", "PAID")),
                    Example("payee", Map("orderId", "ORD-1"), Map("/id", "ORD-1", "/status", "PAID")),
                ]));

        var completed = Complete(contract, CreateThenRead(Paid));

        Assert.Equal("payee", Given(completed, 1).Chosen.Example.Name);
        Assert.Equal(ExampleReuse.Reused, Given(completed, 1).Provenance.Reuse);
        Assert.Empty(completed.Designed.Stream());
    }

    [Fact]
    public void AnAcceptedExampleOfTheSameIdentifierAtAnotherStateFlagsTheStep()
    {
        var contract = Contract(
            Creation(),
            Operation(
                GetOrder,
                "getOrder",
                [StatusField],
                [Example("lue", Map("orderId", "ORD-1"), Map("/id", "ORD-1", "/status", "CREATED"))]));

        Assert.Equal(new FlaggedStep(StepFlag.NoCoherentExample, GetOrder), Outcome(Complete(contract, CreateThenRead(Paid)), 1));
    }

    [Fact]
    public void AStepNamesItsOperationByIdentifierQualifiedIdentifierOrPath()
    {
        var workflow = Workflow(
            "place",
            Step("create", "$sourceDescriptions.order-api.createOrder"),
            new WrittenStep(
                "read",
                new WrittenCall(
                    new WrittenOperation(null, "{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get"),
                    Exchange(Map("orderId", FromCreate), Map(), []))));

        var completed = Complete(Orders(), workflow);

        Assert.Equal(new OperationKey(CreateOrder), Given(completed, 0).Chosen.Operation.Key);
        Assert.Equal(new OperationKey(GetOrder), Given(completed, 1).Chosen.Operation.Key);
    }

    [Fact]
    public void AStepOnAnOperationTheContractDoesNotHoldIsFlaggedAndTheOthersAreCompleted()
    {
        var workflow = Workflow(
            "cancel",
            Step("create", "createOrder"),
            new WrittenStep("cancel", Call("cancelOrder", Map("orderId", FromCreate))),
            new WrittenStep("sub", new WrittenCall(new WrittenOperation(null, null), Exchange(Map(), Map(), []))),
            new WrittenStep("odd", Call("cancel order!", Map())),
            new WrittenStep("read", Call("getOrder", Map("orderId", "$steps.cancel.outputs.orderId"))));

        var completed = Complete(Orders(), workflow);

        Assert.Equal(new FlaggedStep(StepFlag.NoOperation, "cancelOrder"), Outcome(completed, 1));
        Assert.Equal(new FlaggedStep(StepFlag.NoOperation, string.Empty), Outcome(completed, 2));
        Assert.Equal(new FlaggedStep(StepFlag.NoOperation, string.Empty), Outcome(completed, 3));
        Assert.Empty(Given(completed, 4).Provenance.Values);
    }

    [Fact]
    public void AnOperationPathThatIsTheJsonPointerAloneNamesItsOperation() =>
        Assert.Equal(
            new OperationKey(CreateOrder),
            Given(
                Complete(
                    Orders(),
                    Workflow("w", new WrittenStep("s", new WrittenCall(new WrittenOperation(null, "#/paths/~1orders/post"), Exchange(Map(), Map(), []))))),
                0).Chosen.Operation.Key);

    [Fact]
    public void AnOperationPathThatNamesNoOperationOfTheContractIsFlagged()
    {
        foreach (var path in new[]
        {
            "{$sourceDescriptions.order-api.url}#/paths/~1orders/fetch",
            "https://other.example.com/api.yaml",
            "#/paths/orders/post",
            "#/paths/~1orders~0archive/get",
            "x",
            string.Empty,
        })
        {
            Assert.Equal(
                new FlaggedStep(StepFlag.NoOperation, string.Empty),
                Outcome(
                    Complete(
                        Orders(),
                        Workflow("w", new WrittenStep("s", new WrittenCall(new WrittenOperation(null, path), Exchange(Map(), Map(), []))))),
                    0));
        }
    }

    [Fact]
    public void AnOperationWithoutSuccessResponseOrACriterionOutsideTheEnumerationIsFlagged()
    {
        var failing = new WorkflowOperation(
            new OperationKey("DELETE /orders"),
            new OperationFacts(
                new OperationAddress("purge", new DeclaredParameters([])),
                new OperationBehaviour(
                    new OperationAnswer(null, new AnswerTerms(new EnumeratedFields([]), new ContractLinks([]))),
                    new NamedExamples([]))));
        var contract = Contract(Creation(), failing, Read([]));

        var completed = Complete(
            contract,
            Workflow(
                "w",
                Step("purge", "purge"),
                Step("create", "createOrder"),
                new WrittenStep(
                    "read",
                    new WrittenCall(
                        new WrittenOperation("getOrder", null),
                        Exchange(Map("orderId", FromCreate), Map(), ["$response.body#/status == 'LOST'"])))));

        Assert.Equal(new FlaggedStep(StepFlag.NoSuccessResponse, "DELETE /orders"), Outcome(completed, 0));
        Assert.Equal(new FlaggedStep(StepFlag.CriterionOutsideContract, "status"), Outcome(completed, 2));
    }

    [Fact]
    public void OnlyAStepOutputOfABodyTheEarlierExampleHoldsIsPropagated()
    {
        var outputs = new Dictionary<string, string>
        {
            ["orderId"] = "$response.body#/id",
            ["location"] = "$response.header.Location",
            ["missing"] = "$response.body#/none",
        };
        var workflow = Workflow(
            "w",
            new WrittenStep("create", new WrittenCall(new WrittenOperation("createOrder", null), new WrittenExchange(new Dictionary<string, string>(), new WrittenResults(outputs, [])))),
            new WrittenStep("read", Call("getOrder", Map("orderId", "$steps.create.outputs.location"))),
            new WrittenStep("again", Call("getOrder", Map("orderId", "$steps.create.outputs.missing"))),
            new WrittenStep("literal", Call("getOrder", Map("orderId", "ORD-7"))),
            new WrittenStep("input", Call("getOrder", Map("orderId", "$inputs.orderId"))),
            new WrittenStep("unknown", Call("getOrder", Map("orderId", "$steps.nobody.outputs.orderId"))),
            new WrittenStep("chained", Call("getOrder", Map("orderId", " " + FromCreate + " "))));

        var completed = Complete(Orders(), workflow);

        foreach (var index in new[] { 1, 2, 4, 5 })
        {
            Assert.True(Given(completed, index).Provenance.Values.Count == 0, "step " + index);
        }

        Assert.Equal([new PropagatedValue("orderId", new PropagatedSource("ORD-7", "ORD-7"))], Given(completed, 3).Provenance.Values);
        Assert.Equal(Map("orderId", "ORD-7"), Sorted(Given(completed, 3).Chosen.Example.Scalars.Parameters));
        Assert.Equal([new PropagatedValue("orderId", new PropagatedSource(FromCreate, "ORD-1"))], Given(completed, 6).Provenance.Values);
    }

    [Fact]
    public void TheSameOperationAndValuesGiveOneExampleAndANameTakenIsSuffixed()
    {
        var contract = Contract(
            Creation(),
            Read([Example("arazzo place read", Map("orderId", "ORD-0"), Map("/id", "ORD-0", "/status", "CREATED"))]));
        var place = Workflow("place", Step("create", "createOrder"), new WrittenStep("read", Read(Paid)), new WrittenStep("reread", Read(Paid)));

        var completed = Complete(contract, place, Workflow("place", Step("create", "createOrder"), new WrittenStep("read", Read(Paid))));

        Assert.Equal(["arazzo place read-2"], completed.Designed.Stream().Select(example => example.Name()));
        Assert.Equal("arazzo place read-2", Given(completed, 2).Chosen.Example.Name);
        Assert.Equal(ExampleReuse.Designed, Given(completed, 2).Provenance.Reuse);
        Assert.Equal("arazzo place read-2", ((GivenExample)completed.Workflows[1].Steps[1].Outcome).Chosen.Example.Name);
    }

    [Fact]
    public void NoExampleWhenTheRestContractLacksTheOperationOrTheDesignCannotHoldTheCriterion()
    {
        var contract = Contract(Creation(), Read([]), Operation("GET /archives", "getArchive", [], []));

        var completed = Complete(
            contract,
            Workflow(
                "w",
                Step("create", "createOrder"),
                Step("archive", "getArchive"),
                new WrittenStep(
                    "read",
                    new WrittenCall(
                        new WrittenOperation("getOrder", null),
                        Exchange(Map(), Map(), ["$response.body#/label == 'gift'", "$statusCode == 200"])))));

        Assert.Equal(new FlaggedStep(StepFlag.NoExample, "GET /archives"), Outcome(completed, 1));
        Assert.Equal(new FlaggedStep(StepFlag.NoCoherentExample, GetOrder), Outcome(completed, 2));
    }

    [Fact]
    public void AtMostTwentyWorkflowsOfTwentyStepsAreRead()
    {
        var steps = Enumerable.Range(1, 22).Select(index => Step("s" + index, "createOrder")).ToList();
        var workflows = new List<WrittenWorkflow> { new("long", steps.ToValueList()) };
        workflows.AddRange(Enumerable.Range(0, 20).Select(index => Workflow("w" + index, Step("create", "createOrder"))));

        var completed = ArazzoExampleDesigner.Complete(new WrittenWorkflows(workflows.ToValueList()), new ArazzoContract(Orders(), Rest()), Resolution);

        Assert.Equal(ArazzoExampleDesigner.MostWorkflows, completed.Workflows.Count);
        var read = completed.Workflows[0].Steps;
        Assert.Equal(21, read.Count);
        Assert.Equal(new StepHeading(1, "s1"), read[0].Heading);
        Assert.Equal(20, Complete(Orders(), new WrittenWorkflow("twenty", steps.Take(20).ToValueList())).Workflows[0].Steps.Count);
        Assert.Equal(new CompletedStep(new StepHeading(21, "s21"), new FlaggedStep(StepFlag.TooManySteps, "22")), read[^1]);
    }

    [Fact]
    public void ALiteralIdentifierIsTakenAsWrittenAndAnAcceptedExampleOfItAtAnotherStateFlagsTheStep()
    {
        var contract = Contract(
            Creation(),
            Read([Example("lue", Map("orderId", "ORD-0"), Map("/id", "ORD-0", "/status", "CREATED"))]));

        var completed = Complete(contract, Workflow("w", new WrittenStep("seven", LiteralRead("ORD-7")), new WrittenStep("zero", LiteralRead("ORD-0"))));

        var seven = Given(completed, 0);
        Assert.Equal(ExampleReuse.Designed, seven.Provenance.Reuse);
        Assert.Equal(Map("orderId", "ORD-7"), Sorted(seven.Chosen.Example.Scalars.Parameters));
        Assert.Equal(new FlaggedStep(StepFlag.NoCoherentExample, GetOrder), Outcome(completed, 1));
        var designed = completed.Designed.Stream().First();
        Assert.Equal(
            ["arazzo ORD-7", "arazzo ORD-7", "arazzo " + Paid],
            [Origin(designed, "request.parameters.orderId"), Origin(designed, "response.body.id"), Origin(designed, "response.body.status")]);
    }

    [Fact]
    public void ANewExampleDrawsAPathValueNoAcceptedExampleTakesAndItsBodyIdAnswersIt()
    {
        var contract = Contract(
            Creation(),
            Read([Example("lue", Map("orderId", "ORD-0"), Map("/id", "ORD-0", "/status", "CREATED"))]));

        var completed = Complete(
            contract,
            Workflow(
                "w",
                new WrittenStep(
                    "input",
                    new WrittenCall(new WrittenOperation("getOrder", null), Exchange(Map("orderId", "$inputs.orderId"), Map(), [Paid])))));

        var drawn = completed.Designed.Stream().First();
        Assert.Equal(
            ["dispatch key", "dispatch key", "arazzo " + Paid],
            [Origin(drawn, "request.parameters.orderId"), Origin(drawn, "response.body.id"), Origin(drawn, "response.body.status")]);
        var designed = Given(completed, 0).Chosen.Example;
        Assert.Equal(Map("orderId", "ORD-0-2"), Sorted(designed.Scalars.Parameters));
        var twice = Complete(
            contract,
            Workflow(
                "w",
                new WrittenStep("paid", InputRead(Paid)),
                new WrittenStep("refused", InputRead("$response.body#/total == 'abc'")),
                new WrittenStep("total", InputRead("$response.body#/total == '42.5'"))));
        Assert.Equal(Map("orderId", "ORD-0-2"), Sorted(Given(twice, 0).Chosen.Example.Scalars.Parameters));
        Assert.Equal(Map("orderId", "ORD-0-3"), Sorted(Given(twice, 2).Chosen.Example.Scalars.Parameters));
        Assert.Equal(["ORD-0-2", "PAID"], [designed.Scalars.Body["/id"], designed.Scalars.Body["/status"]]);
    }

    [Fact]
    public void APathParameterThatAdmitsNoOtherValueFlagsTheStepRatherThanTakeAnotherExamplesPath()
    {
        foreach (var orderId in new[] { Schemas.Patterned("^ORD-000000$", "\"ORD-000000\""), Schemas.Enumerated("string", "\"ORD-000000\"") })
        {
            var accepted = Contract(
                Creation(),
                Read([Example("lue", Map("orderId", "ORD-000000"), Map("/id", "ORD-000000", "/status", "CREATED"))]));
            var paid = ArazzoExampleDesigner.Complete(
                new WrittenWorkflows([Workflow("w", new WrittenStep("paid", InputRead(Paid)))], [OrderApi]),
                new ArazzoContract(accepted, Rest(orderId)),
                Resolution);
            Assert.Equal(new FlaggedStep(StepFlag.NoCoherentExample, GetOrder), Outcome(paid, 0));

            var twice = ArazzoExampleDesigner.Complete(
                new WrittenWorkflows(
                    [Workflow("w", new WrittenStep("paid", InputRead(Paid)), new WrittenStep("total", InputRead("$response.body#/total == '42.5'")))],
                    [OrderApi]),
                new ArazzoContract(Orders(), Rest(orderId)),
                Resolution);
            Assert.Equal(Map("orderId", "ORD-000000"), Sorted(Given(twice, 0).Chosen.Example.Scalars.Parameters));
            Assert.Equal(new FlaggedStep(StepFlag.NoCoherentExample, GetOrder), Outcome(twice, 1));
        }
    }

    [Fact]
    public void APathParameterWhosePatternAdmitsAnotherValueTakesItRatherThanFlagTheStep()
    {
        var designed = ArazzoExampleDesigner.Complete(
            new WrittenWorkflows([Workflow("w", new WrittenStep("paid", InputRead(Paid)))], [OrderApi]),
            new ArazzoContract(
                Contract(Creation(), Read([Example("lue", Map("orderId", "ORD-000000"), Map("/id", "ORD-000000", "/status", "CREATED"))])),
                Rest(Schemas.Patterned("^ORD-[0-9]{6}$", "\"ORD-000000\""))),
            Resolution);

        var order = Given(designed, 0).Chosen.Example.Scalars.Parameters["orderId"];
        Assert.Matches("^ORD-[0-9]{6}$", order);
        Assert.NotEqual("ORD-000000", order);
    }

    [Fact]
    public void APathParameterThatEnumeratesAnotherValueTakesItRatherThanFlagTheStep()
    {
        var accepted = Contract(
            Creation(),
            Read([Example("lue", Map("orderId", "ORD-000000"), Map("/id", "ORD-000000", "/status", "CREATED"))]));

        var paid = ArazzoExampleDesigner.Complete(
            new WrittenWorkflows([Workflow("w", new WrittenStep("paid", InputRead(Paid)))], [OrderApi]),
            new ArazzoContract(
                accepted,
                Rest(
                    new SchemaSpecification(
                        new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"ORD-000000\""), new ExampleValue("\"ORD-000001\"")])),
                        new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())))),
            Resolution);

        Assert.Equal(Map("orderId", "ORD-000001"), Sorted(Given(paid, 0).Chosen.Example.Scalars.Parameters));
    }

    [Fact]
    public void APathValueIsHeldAsTextNotAsANumber()
    {
        var contract = Contract(
            Creation(),
            Read([Example("lue", Map("orderId", "7"), Map("/id", "7", "/status", "PAID"))]));

        var completed = Complete(contract, Workflow("w", new WrittenStep("read", LiteralRead("007"))));

        Assert.Equal(Map("orderId", "007"), Sorted(Given(completed, 0).Chosen.Example.Scalars.Parameters));
        Assert.Equal(ExampleReuse.Designed, Given(completed, 0).Provenance.Reuse);
    }

    [Fact]
    public void TheContractStandsForTheSourceDescriptionWhoseStepsItResolvesMost()
    {
        var workflow = Workflow(
            "w",
            Step("create", "$sourceDescriptions.orders.createOrder"),
            Step("read", "$sourceDescriptions.orders.getOrder"),
            Step("pay", "$sourceDescriptions.payments.createOrder"),
            new WrittenStep(
                "path",
                new WrittenCall(
                    new WrittenOperation(null, "{$sourceDescriptions.payments.url}#/paths/~1refunds/post"),
                    Exchange(Map(), Map(), []))));

        var completed = ArazzoExampleDesigner.Complete(
            new WrittenWorkflows([workflow], [new WrittenSource("payments", "../payments.yaml"), new WrittenSource("orders", "../o.yaml")]),
            new ArazzoContract(Orders(), Rest()),
            Resolution);

        Assert.Equal(new OperationKey(CreateOrder), Given(completed, 0).Chosen.Operation.Key);
        Assert.Equal(new OperationKey(GetOrder), Given(completed, 1).Chosen.Operation.Key);
        Assert.Equal(new FlaggedStep(StepFlag.NoOperation, "payments.createOrder"), Outcome(completed, 2));
        Assert.Equal(new FlaggedStep(StepFlag.NoOperation, "payments"), Outcome(completed, 3));
    }

    [Fact]
    public void OnEqualStepsTheSourceWhoseUrlNamesTheContractFileWins()
    {
        var sources = new[]
        {
            new WrittenSource("other", "https://example.com/other.yaml"),
            new WrittenSource("orders", "https://example.com/api/order-api-2.0.yaml?raw=1"),
        };
        var workflow = Workflow("w", Step("a", "$sourceDescriptions.other.createOrder"), Step("b", "$sourceDescriptions.orders.createOrder"));

        var completed = ArazzoExampleDesigner.Complete(
            new WrittenWorkflows([workflow], sources.ToValueList()),
            new ArazzoContract(Orders(), Rest()),
            Resolution);

        Assert.Equal(new FlaggedStep(StepFlag.NoOperation, "other.createOrder"), Outcome(completed, 0));
        Assert.IsType<GivenExample>(Outcome(completed, 1));
        Assert.Null(
            ArazzoSources.ContractOf(
                new WrittenWorkflows([], [new WrittenSource("x", "a.yaml"), new WrittenSource("y", "b.yaml")]),
                Orders()));
        Assert.Equal("orders", ArazzoSources.ContractOf(new WrittenWorkflows([], sources.Skip(1).Take(1).ToValueList()), Orders()));
    }

    [Fact]
    public void ANumericCriterionIsHeldByTheSameNumberHoweverWritten()
    {
        var contract = Contract(
            Creation(),
            Read(
                [
                    Example("autre", Map("orderId", "ORD-1"), Map("/id", "ORD-1", "/status", "PAID", "/total", "43")),
                    Example("lue", Map("orderId", "ORD-1"), Map("/id", "ORD-1", "/status", "PAID", "/total", "42.5")),
                ]));

        var completed = Complete(contract, Workflow("w", Step("create", "createOrder"), new WrittenStep("read", Read("$response.body#/total == '42.50'"))));

        Assert.Equal("lue", Given(completed, 1).Chosen.Example.Name);
        Assert.Equal(ExampleReuse.Reused, Given(completed, 1).Provenance.Reuse);
    }

    [Fact]
    public void OnlyAParameterNamedAsAnIdentifierEndsThePathOfTheResource() =>
        Assert.Equal(
            ["orderId", "order_id", "order-id", null, null, null],
            IdentifierKeys.Select(key => PropagatedValues.IdentifierOf(new OperationKey(key))));

    [Fact]
    public void ACriterionTheSchemaRefusesOrAnotherStatusCodeFlagsTheStep()
    {
        var completed = Complete(
            Orders(),
            Workflow(
                "w",
                Step("create", "createOrder"),
                new WrittenStep("typed", Read("$response.body#/total == 'abc'")),
                new WrittenStep(
                    "created",
                    new WrittenCall(new WrittenOperation("getOrder", null), Exchange(Map("orderId", FromCreate), Map(), ["$statusCode == 201"]))),
                new WrittenStep("number", Read("$response.body#/total == '42.5'"))));

        Assert.Equal(new FlaggedStep(StepFlag.CriterionOutsideContract, "total"), Outcome(completed, 1));
        Assert.Equal(new FlaggedStep(StepFlag.CriterionOutsideContract, "$statusCode"), Outcome(completed, 2));
        Assert.Equal("42.5", Given(completed, 3).Chosen.Example.Scalars.Body["/total"]);
    }

    [Fact]
    public void APropagatedValueTheFieldsSchemaRefusesIsNotWritten()
    {
        var values = new StepRequirements([new PropagatedValue("page", new PropagatedSource(FromCreate, "ORD-1"))], []).Source();

        Assert.Null(values.ValueOf(new ValueField(new OperationKey("GET /orders"), ValuePath.Parameter("page"), "page", Schemas.Scalar("integer"), null)));
        Assert.Equal(
            new ExampleValue("3"),
            new StepRequirements([new PropagatedValue("page", new PropagatedSource("3", "3"))], []).Source()
                .ValueOf(new ValueField(new OperationKey("GET /orders"), ValuePath.Parameter("page"), "page", Schemas.Scalar("integer"), null))?.Value);
    }

    [Fact]
    public void ADrawnIdentifierGoesToTheIdOnlyAsItsSchemaAcceptsIt()
    {
        var key = new ValueOrigin(ValueRank.Technique, "dispatch key");
        var id = ValuePath.ResponseBody().Property("id");
        var text = new DrawnIdentifier("orderId", new ResolvedValue(ExampleValue.OfText("ORD-0"), key));
        var number = new DrawnIdentifier("orderId", new ResolvedValue(new ExampleValue("7"), key));

        Assert.Null(text.ValueOf(new ValueField(new OperationKey(GetOrder), id, "id", Schemas.Scalar("integer"), null)));
        Assert.Equal(
            new ResolvedValue(ExampleValue.OfText("7"), key),
            number.ValueOf(new ValueField(new OperationKey(GetOrder), id, "id", Schemas.Scalar("string"), null)));
        Assert.Equal(
            new ResolvedValue(new ExampleValue("7"), key),
            number.ValueOf(new ValueField(new OperationKey(GetOrder), id, "id", Schemas.Scalar("integer"), null)));
        Assert.Equal(
            new ResolvedValue(ExampleValue.OfText("ORD-0"), key),
            text.ValueOf(new ValueField(new OperationKey(GetOrder), ValuePath.Parameter("orderId"), "orderId", Schemas.Scalar("integer"), null)));
        Assert.Null(
            text.ValueOf(
                new ValueField(
                    new OperationKey(GetOrder),
                    id,
                    "id",
                    Schemas.Object("id", Schemas.Scalar("string"), "status", Schemas.Scalar("string"), "total", Schemas.Scalar("number")),
                    null)));
        Assert.Null(text.ValueOf(new ValueField(new OperationKey(GetOrder), ValuePath.ResponseBody().Property("status"), "status", Schemas.Scalar("string"), null)));
    }

    [Fact]
    public void ACriterionOnTheIdNamesTheResourceTheRequestTakes()
    {
        var contract = Contract(
            Creation(),
            Read([Example("lue", Map("orderId", "ORD-0"), Map("/id", "ORD-0", "/status", "CREATED"))]));

        var completed = Complete(contract, Workflow("w", new WrittenStep("nine", InputRead("$response.body#/id == 'ORD-9'"))));

        var designed = Given(completed, 0).Chosen.Example;
        Assert.Equal(Map("orderId", "ORD-9"), Sorted(designed.Scalars.Parameters));
        Assert.Equal("ORD-9", designed.Scalars.Body["/id"]);
        var nine = completed.Designed.Stream().First();
        Assert.Equal(
            ["arazzo $response.body#/id == 'ORD-9'", "arazzo $response.body#/id == 'ORD-9'"],
            [Origin(nine, "request.parameters.orderId"), Origin(nine, "response.body.id")]);
    }

    [Fact]
    public void TheIdOfTheResourceTheRequestNamesTakesItsIdentifierNotOfAnotherResource()
    {
        var values = new StepRequirements(
            [
                new PropagatedValue("customerId", new PropagatedSource("CUS-1", "CUS-1")),
                new PropagatedValue("orderId", new PropagatedSource(FromCreate, "ORD-1")),
            ],
            []).Source();
        var id = ValuePath.ResponseBody().Property("id");

        Assert.Equal(
            ExampleValue.OfText("ORD-1"),
            values.ValueOf(new ValueField(new OperationKey(GetOrder), id, "id", Schemas.Scalar("string"), null))?.Value);
        Assert.Null(values.ValueOf(new ValueField(new OperationKey("POST /orders/{orderId}/payments"), id, "id", Schemas.Scalar("string"), null)));
    }

    [Fact]
    public void AnObjectOrAnArrayTakesNoPropagatedValueWhateverItsName()
    {
        var values = new StepRequirements([new PropagatedValue("order", new PropagatedSource("x", "x"))], []).Source();

        Assert.Null(values.ValueOf(new ValueField(new OperationKey("GET /orders"), ValuePath.ResponseBody().Property("order"), "order", Schemas.Object("id", Schemas.Scalar("string")), null)));
        Assert.Null(values.ValueOf(new ValueField(new OperationKey("GET /orders"), ValuePath.ResponseBody().Property("order"), "order", Schemas.Array(Schemas.Scalar("string")), null)));
    }

    [Fact]
    public void TheIdTakesTheValueWrittenForAFieldOfItsNameBeforeTheIdentifierOfThePath()
    {
        var values = new StepRequirements(
            [
                new PropagatedValue("orderId", new PropagatedSource("ORD-1", "ORD-1")),
                new PropagatedValue("id", new PropagatedSource("ORD-2", "ORD-2")),
            ],
            []).Source();

        Assert.Equal(
            ExampleValue.OfText("ORD-2"),
            values.ValueOf(new ValueField(new OperationKey(GetOrder), ValuePath.ResponseBody().Property("id"), "id", Schemas.Scalar("string"), null))?.Value);
    }

    [Fact]
    public void OnlyTheIdentifierOfThePathTakesTheValueACriterionAsksOfTheId()
    {
        var values = new StepRequirements([new PropagatedValue("id", new PropagatedSource("ORD-2", "ORD-2"))], []).Source();

        Assert.Equal(
            ExampleValue.OfText("ORD-2"),
            values.ValueOf(new ValueField(new OperationKey(GetOrder), ValuePath.Parameter("orderId"), "orderId", Schemas.Scalar("string"), null))?.Value);
        Assert.Null(values.ValueOf(new ValueField(new OperationKey(GetOrder), ValuePath.ResponseBody().Property("status"), "status", Schemas.Scalar("string"), null)));
        Assert.Null(values.ValueOf(new ValueField(new OperationKey(GetOrder), ValuePath.Parameter("page"), "page", Schemas.Scalar("string"), null)));
    }

    [Fact]
    public void ADrawnIdentifierIsAnsweredByTheBodyEvenWhenTheStepSetsAnotherParameter()
    {
        const string Line = "GET /orders/{orderId}/lines/{lineId}";
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["orderId"] = Schemas.WithExample("string", null, "\"ORD-0\""),
            ["lineId"] = Schemas.WithExample("string", null, "\"L-1\""),
        };
        var rest = RestOf(Rest(Line, new ParameterSpecifications(parameters), Order()));
        var step = new WrittenStep(
            "read",
            new WrittenCall(new WrittenOperation("getLine", null), Exchange(Map("orderId", "ORD-5", "lineId", "$inputs.lineId"), Map(), [Paid])));

        var completed = Complete(Contract(Operation(Line, "getLine", [StatusField], [])), rest, Workflow("w", step));

        var designed = Given(completed, 0).Chosen.Example;
        Assert.Equal("ORD-5", designed.Scalars.Parameters["orderId"]);
        Assert.Equal(designed.Scalars.Parameters["lineId"], designed.Scalars.Body["/id"]);
    }

    [Fact]
    public void ACriterionOnTheIdIsAnsweredEvenWhenThePathParameterCannotTakeThatValue()
    {
        var rest = Rest(Schemas.Patterned("^X-[0-9]+$", "\"X-0\""));

        var completed = ArazzoExampleDesigner.Complete(
            new WrittenWorkflows([Workflow("w", new WrittenStep("nine", InputRead("$response.body#/id == 'ORD-9'")))], [OrderApi]),
            new ArazzoContract(Orders(), rest),
            Resolution);

        var designed = Given(completed, 0).Chosen.Example;
        Assert.Equal("ORD-9", designed.Scalars.Body["/id"]);
        Assert.StartsWith("X-", designed.Scalars.Parameters["orderId"], StringComparison.Ordinal);
    }

    [Fact]
    public void ADrawnIdentifierIsAnsweredByTheBodyEvenWhenTheStepAsksNothingOfTheResponse()
    {
        var step = new WrittenStep("read", new WrittenCall(new WrittenOperation("getOrder", null), Exchange(Map("orderId", "$inputs.orderId"), Map(), [])));

        var completed = Complete(Orders(), Rest(), Workflow("w", step));

        var designed = Given(completed, 0).Chosen.Example;
        Assert.Equal(designed.Scalars.Parameters["orderId"], designed.Scalars.Body["/id"]);
    }

    [Fact]
    public void AStepOnAnOperationTheRestContractGivesNoSuccessResponseIsFlaggedNotFailed()
    {
        var rest = RestOf(
            new ContractOperation(
                new OperationKey(GetOrder),
                new OperationSpecification(
                    new RequestSpecification(ParameterSpecifications.None(), null),
                    new ResponseSpecifications([ContentResponse.Of("404", null)]))));

        var completed = Complete(Orders(), rest, Workflow("w", new WrittenStep("read", InputRead(Paid))));

        Assert.Equal(new FlaggedStep(StepFlag.NoExample, GetOrder), Outcome(completed, 0));
    }

    [Fact]
    public void AStepOnAPathParameterTheRestContractDoesNotDeclareStillGetsItsExample()
    {
        var rest = RestOf(Rest(GetOrder, ParameterSpecifications.None(), Order()));

        var completed = Complete(Orders(), rest, Workflow("w", new WrittenStep("read", InputRead(Paid))));

        Assert.IsType<GivenExample>(Outcome(completed, 0));
    }

    [Fact]
    public void AnOperationWithoutPathParameterIsNeverServedElsewhereSoAnotherStateGetsItsOwnExample()
    {
        var step = new WrittenStep("pay", new WrittenCall(new WrittenOperation("createOrder", null), Exchange(Map(), Map(), [Paid])));

        var completed = Complete(Orders(), Rest(), Workflow("w", step));

        Assert.Equal(ExampleReuse.Designed, Given(completed, 0).Provenance.Reuse);
    }

    [Fact]
    public void AnExampleSharingOnlyOneOfTwoPathParametersWithAnotherIsNotServedElsewhere()
    {
        const string Line = "GET /orders/{orderId}/lines/{lineId}";
        var onlyOrder = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"ORD-0\"")])),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["orderId"] = onlyOrder,
            ["lineId"] = Schemas.WithExample("string", null, "\"L-1\""),
        };
        var rest = RestOf(Rest(Line, new ParameterSpecifications(parameters), Order()));
        var contract = Contract(
            Operation(Line, "getLine", [StatusField], [Example("lue", Map("orderId", "ORD-0", "lineId", "L-1"), Map("/id", "L-1", "/status", "CREATED"))]));
        var step = new WrittenStep(
            "read",
            new WrittenCall(new WrittenOperation("getLine", null), Exchange(Map("orderId", "$inputs.orderId", "lineId", "$inputs.lineId"), Map(), [Paid])));

        var completed = Complete(contract, rest, Workflow("w", step));

        var designed = Given(completed, 0).Chosen.Example;
        Assert.Equal("ORD-0", designed.Scalars.Parameters["orderId"]);
        Assert.NotEqual("L-1", designed.Scalars.Parameters["lineId"]);
    }

    [Fact]
    public void TwoExamplesDesignedForTheSameOperationAndStepNameGetDistinctNames()
    {
        var contract = Orders();

        var completed = Complete(
            contract,
            Rest(),
            Workflow("place", new WrittenStep("read", LiteralRead("ORD-7"))),
            Workflow("place", new WrittenStep("read", LiteralRead("ORD-8"))));

        Assert.Equal(["arazzo place read", "arazzo place read-2"], completed.Designed.Stream().Select(example => example.Name()));
    }

    private static SchemaSpecification Order() =>
        Schemas.Object("id", Schemas.Scalar("string"), "status", Schemas.Scalar("string"), "total", Schemas.Scalar("number"));

    private static RestContract RestOf(params ContractOperation[] operations) =>
        new(ApiIdentity.Of("Order API", "1.3"), new ContractPaths(new ContractOperations([Rest(CreateOrder, ParameterSpecifications.None(), Order()), .. operations])));

    private static CompletedWorkflows Complete(WorkflowContract contract, RestContract rest, params WrittenWorkflow[] workflows) =>
        ArazzoExampleDesigner.Complete(new WrittenWorkflows([.. workflows], [OrderApi]), new ArazzoContract(contract, rest), Resolution);

    private static CompletedWorkflows Complete(WorkflowContract contract, params WrittenWorkflow[] workflows) =>
        ArazzoExampleDesigner.Complete(new WrittenWorkflows([.. workflows], [OrderApi]), new ArazzoContract(contract, Rest()), Resolution);

    private static WorkflowContract Orders() => Contract(Creation(), Read([]));

    private static WorkflowOperation Creation() =>
        Operation(CreateOrder, "createOrder", [StatusField], [Example("creee", Map(), Map("/id", "ORD-1", "/status", "CREATED"))]);

    private static WorkflowOperation Read(IReadOnlyList<NamedExample> examples) => Operation(GetOrder, "getOrder", [StatusField], examples);

    private static RestContract Rest() => Rest(Schemas.WithExample("string", null, "\"ORD-0\""));

    private static RestContract Rest(SchemaSpecification orderId)
    {
        var order = Schemas.Object("id", Schemas.Scalar("string"), "status", Schemas.Scalar("string"), "total", Schemas.Scalar("number"));
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["orderId"] = orderId };
        return new RestContract(
            ApiIdentity.Of("Order API", "1.3"),
            new ContractPaths(
                new ContractOperations(
                [
                    Rest(CreateOrder, ParameterSpecifications.None(), order),
                    Rest(GetOrder, new ParameterSpecifications(parameters), order),
                ])));
    }

    private static ContractOperation Rest(string key, ParameterSpecifications parameters, SchemaSpecification body) =>
        new(
            new OperationKey(key),
            new OperationSpecification(
                new RequestSpecification(parameters, null),
                new ResponseSpecifications(
                    [ContentResponse.Of("200", new DeclaredContent(Json, new BodySpecification(body, DeclaredExamples.None())))])));

    private static WrittenWorkflow CreateThenRead(string criterion) =>
        Workflow("place", Step("create", "createOrder"), new WrittenStep("read", Read(criterion)));

    private static WrittenCall Read(string criterion) =>
        new(new WrittenOperation("getOrder", null), Exchange(Map("orderId", FromCreate), Map(), ["$statusCode == 200", criterion]));

    private static string Origin(Example example, string path) =>
        example.Values().Values.FirstOrDefault(trace => trace.Path.Text == path)?.Origin().Source
        ?? throw new Xunit.Sdk.XunitException(path + " in " + example.Values());

    private static WrittenCall InputRead(string criterion) =>
        new(new WrittenOperation("getOrder", null), Exchange(Map("orderId", "$inputs.orderId"), Map(), [criterion]));

    private static WrittenCall LiteralRead(string orderId) =>
        new(new WrittenOperation("getOrder", null), Exchange(Map("orderId", orderId), Map(), [Paid]));

    private static WrittenWorkflow Workflow(string id, params WrittenStep[] steps) => new(id, [.. steps]);

    private static WrittenStep Step(string id, string operationId) =>
        new(id, new WrittenCall(new WrittenOperation(operationId, null), Exchange(Map(), Map("orderId", "$response.body#/id"), [])));

    private static WrittenCall Call(string operationId, Dictionary<string, string> parameters) =>
        new(new WrittenOperation(operationId, null), Exchange(parameters, Map(), []));

    private static WrittenExchange Exchange(Dictionary<string, string> parameters, Dictionary<string, string> outputs, IReadOnlyList<string> criteria) =>
        new(new Dictionary<string, string>(parameters), new WrittenResults(new Dictionary<string, string>(outputs), criteria));

    private static IStepOutcome Outcome(CompletedWorkflows completed, int index) => completed.Workflows[0].Steps[index].Outcome;

    private static GivenExample Given(CompletedWorkflows completed, int index) => Assert.IsType<GivenExample>(Outcome(completed, index));

    private static Dictionary<string, string> Map(params string[] keysAndValues) =>
        Enumerable.Range(0, keysAndValues.Length / 2).ToDictionary(index => keysAndValues[2 * index], index => keysAndValues[(2 * index) + 1]);

    private static Dictionary<string, string> Sorted(IReadOnlyDictionary<string, string> values) =>
        values.ToDictionary(pair => pair.Key, pair => pair.Value);

    [Fact]
    public void TheTechniqueOfAnExistingWorkflowIsSelectedByNoCode()
    {
        Assert.Throws<TechniqueNotSupportedException>(() => Technique.WithText("arazzo"));
        Assert.Throws<TechniqueNotSupportedException>(() => AlgorithmCatalog.Of([]).TechniqueFor(Technique.Arazzo));
    }
}
