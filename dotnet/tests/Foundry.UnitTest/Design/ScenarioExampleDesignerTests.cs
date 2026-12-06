using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The examples scenarios produce (story #18, E1.3): one per Examples row, rank 2 of PRD §9 under the contract, a row
/// outside the contract noted <c>OutsideContract</c> and never written. Port of ScenarioExampleDesignerTest.java.
/// </summary>
public sealed class ScenarioExampleDesignerTests
{
    private const string Feature = "features/pastry.feature";

    private static readonly OperationKey Order = new("POST /orders");
    private static readonly OperationKey Read = new("GET /pastry/{name}");
    private static readonly OperationKey Cancel = new("DELETE /orders/{id}");

    private static readonly ValueResolution Resolution = ValueResolution.Of(
        new Seed("4211"),
        ExamplesMode.Complete,
        ValueLanguage.Fr,
        new SeededDrawSource());

    [Fact]
    public void AParameterWrittenAsAColumnTakesThatColumnOfTheRow()
    {
        var outline = Outline("Commander", Row("Eclair", "M"));

        var example = Design(Link(
            outline,
            Order,
            LinkOrigin.Pattern,
            new Dictionary<string, string> { ["name"] = "<name>", ["size"] = "<taille>", ["quantity"] = "<quantity" })).First();

        Assert.Equal(new ExampleValue("\"Eclair\""), Trace(example, "request.body.name").Value());
        Assert.Equal(new ExampleValue("\"<taille>\""), Trace(example, "request.body.size").Value());
        Assert.Equal(new ExampleValue("\"<quantity\""), Trace(example, "request.body.quantity").Value());
    }

    [Fact]
    public void ARejectedParameterIsNotedOnItsPath()
    {
        var outline = Scenario.Of(
            Feature,
            "Consulter",
            [],
            [],
            new ScenarioRows([Cells(new Dictionary<string, string> { ["name"] = "x", ["ignored"] = "y" })]));

        var example = Design(Link(outline, Read, LinkOrigin.Tag, new Dictionary<string, string>())).First();

        Assert.Equal([new ValueNote(new ValuePath("request.parameters.name"), "OutsideContract")], example.Values().Notes);
    }

    [Fact]
    public void AnOperationTheContractLacksOrWithoutSuccessResponseGivesNoExample()
    {
        var plain = Scenario.Of(Feature, "Annuler", [], [], ScenarioRows.None());

        Assert.Empty(Design(Link(plain, Cancel, LinkOrigin.Tag, new Dictionary<string, string>())));
        Assert.Empty(
            ScenarioExampleDesigner.Design(
                Contract(new ContractOperation(
                    Order,
                    new OperationSpecification(
                        new RequestSpecification(ParameterSpecifications.None(), null),
                        new ResponseSpecifications([new ResponseSpecification("400", (DeclaredContent?)null)])))),
                new ScenarioCoverage([Link(plain, Order, LinkOrigin.Tag, new Dictionary<string, string>())], [], []),
                Resolution).Stream());
    }

    [Fact]
    public void TheLinkedScenariosNoExampleCitesAreListedOnceInLinkOrder()
    {
        var cancel = Scenario.Of(Feature, "Annuler", [], [], ScenarioRows.None());
        var order = Scenario.Of(Feature, "Commander", [], [], ScenarioRows.None());
        var read = Scenario.Of(Feature, "Consulter", [], [], ScenarioRows.None());
        var coverage = new ScenarioCoverage(
            [Link(cancel, Cancel, LinkOrigin.Tag, new Dictionary<string, string>()),
                Link(order, Order, LinkOrigin.Tag, new Dictionary<string, string>()),
                Link(read, Cancel, LinkOrigin.Tag, new Dictionary<string, string>()),
                Link(cancel, Cancel, LinkOrigin.Pattern, new Dictionary<string, string>())],
            [],
            []);

        var examples = ScenarioExampleDesigner.Design(Contract(), coverage, Resolution);

        Assert.Equal([cancel.Reference(), read.Reference()], coverage.WithoutExample(examples));
        Assert.DoesNotContain(order.Reference(), coverage.WithoutExample(new ExampleSet(examples.Stream().ToList())));
    }

    [Fact]
    public void TwoScenariosOfTheSameNameGiveTwoExamplesOfDistinctNames()
    {
        var first = Scenario.Of(Feature, "Commander", [], [], ScenarioRows.None());
        var second = Scenario.Of("features/order-flow.feature", "Commander", [], [], ScenarioRows.None());
        var outline = Outline("Commander", Row("Eclair", "M"), Row("Chou", "S"));
        var numbered = Scenario.Of(Feature, "Commander 1", [], [], ScenarioRows.None());
        var third = Scenario.Of("features/delivery.feature", "Commander", [], [], ScenarioRows.None());

        var examples = ScenarioExampleDesigner.Design(
            Contract(),
            new ScenarioCoverage(
                [Link(first, Order, LinkOrigin.Tag, new Dictionary<string, string>()),
                    Link(second, Order, LinkOrigin.Tag, new Dictionary<string, string>()),
                    Link(first, Read, LinkOrigin.Tag, new Dictionary<string, string>()),
                    Link(outline, Order, LinkOrigin.Tag, new Dictionary<string, string>()),
                    Link(numbered, Order, LinkOrigin.Tag, new Dictionary<string, string>()),
                    Link(third, Order, LinkOrigin.Tag, new Dictionary<string, string>())],
                [],
                []),
            Resolution).Stream().ToList();

        Assert.Equal(
            ["POST /orders commander", "POST /orders commander-2", "GET /pastry/{name} commander",
                "POST /orders commander-1", "POST /orders commander-2-2", "POST /orders commander-1-2",
                "POST /orders commander-3"],
            examples.Select(example => example.Operation().Value + " " + example.Name()));
    }

    [Theory]
    [InlineData("string", "Eclair", "\"Eclair\"")]
    [InlineData("integer", "3", "3")]
    [InlineData("integer", "trois", "\"trois\"")]
    [InlineData("number", "4.40", "4.40")]
    [InlineData("boolean", "true", "true")]
    [InlineData("boolean", "false", "false")]
    [InlineData("boolean", "oui", "\"oui\"")]
    [InlineData("string", "3", "\"3\"")]
    [InlineData("integer", "+5", "5")]
    [InlineData("integer", "05", "5")]
    [InlineData("number", ".5", "0.5")]
    [InlineData("number", "5.", "5")]
    [InlineData("integer", " 7 ", "7")]
    [InlineData("number", "1e3", "1E+3")]
    public void ACellIsWrittenAsTheJsonItsSchemaAsks(string type, string text, string json)
    {
        Assert.Equal(new ExampleValue(json), ScenarioCell.Json(Scalar(type), text));
    }

    [Theory]
    [InlineData("integer", "3", true)]
    [InlineData("integer", "3.0", true)]
    [InlineData("integer", "3.5", false)]
    [InlineData("integer", "trois", false)]
    [InlineData("integer", "0", false)]
    [InlineData("integer", "1", true)]
    [InlineData("integer", "10", true)]
    [InlineData("integer", "11", false)]
    [InlineData("number", "0", false)]
    [InlineData("number", "0.01", true)]
    [InlineData("number", "9.99", true)]
    [InlineData("number", "10", false)]
    [InlineData("boolean", "true", true)]
    [InlineData("boolean", "false", true)]
    [InlineData("boolean", "oui", false)]
    [InlineData("string", "anything", true)]
    public void ACellIsAcceptedWithinItsTypeAndRange(string type, string text, bool accepted)
    {
        var range = type == "integer"
            ? new NumericRange(NumericBound.Inclusive(BigDecimal.One), NumericBound.Inclusive(BigDecimal.Ten), null)
            : new NumericRange(new NumericBound(BigDecimal.Zero, true), new NumericBound(BigDecimal.Ten, true), null);
        var schema = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()),
            new SchemaConstraints(range, (string?)null));

        Assert.Equal(accepted, ScenarioCell.Accepted(schema, text));
    }

    [Theory]
    [InlineData("S", true)]
    [InlineData("XL", false)]
    [InlineData("M", true)]
    public void ACellIsAcceptedWhenTheContractEnumeratesIt(string size, bool accepted)
    {
        var schema = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"S\""), new ExampleValue("\"M\"")])),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

        Assert.Equal(accepted, ScenarioCell.Accepted(schema, size));
    }

    [Theory]
    [InlineData("^(S|M|L)$", "M", true)]
    [InlineData("^(S|M|L)$", "XL", false)]
    [InlineData("^[A-Z", "anything", true)]
    public void ACellIsAcceptedWhenItMatchesThePatternAndAnUnreadablePatternJudgesNothing(string pattern, string text, bool accepted)
    {
        var schema = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), pattern));

        Assert.Equal(accepted, ScenarioCell.Accepted(schema, text));
    }

    [Fact]
    public void TheGherkinSourceGivesNoValueToAnObjectAnArrayOrAnUnnamedField()
    {
        var values = new GherkinValues(
            ScenarioReference.Of(Feature, "Commander"),
            Cells(new Dictionary<string, string> { ["customer"] = "Claire", ["lines"] = "3", ["Postal_Code"] = "75011" }));

        Assert.Equal(ValueRank.Gherkin, values.Rank);
        Assert.Null(values.ValueOf(Field("customer", SchemaType.Of("object"))));
        Assert.Null(values.ValueOf(Field("lines", SchemaType.Of("array"))));
        Assert.Null(values.ValueOf(Field("price", SchemaType.Of("number"))));
        Assert.Equal(new ExampleValue("\"75011\""), values.ValueOf(Field("postalCode", SchemaType.Of("string")))?.Value);
    }

    [Fact]
    public void AFeatureDocumentHasAPathAndAContent()
    {
        Assert.Throws<ArgumentException>(() => new FeatureDocument(" ", "Feature: x"));
        Assert.Throws<ArgumentException>(() => new FeatureDocument(null!, "Feature: x"));
        Assert.Throws<ArgumentException>(() => new FeatureDocument(Feature, ""));
        Assert.Throws<ArgumentException>(() => new FeatureDocument(Feature, null!));
        Assert.Equal(Feature, new FeatureDocument(Feature, "Feature: x").Path);
    }

    [Fact]
    public void RowsAreCopiedAndCannotChange()
    {
        var cells = Row("Eclair", "M");
        var rows = new ScenarioRows([cells]);
        cells["size"] = "XL";

        Assert.Equal(new ScenarioRows([Row("Eclair", "M")]), rows);

        // Java also asserts UnsupportedOperationException on rows().getFirst().put(..): a row is an IReadOnlyDictionary here,
        // so a write does not compile.
        Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(rows.Rows[0]);
    }

    [Fact]
    public void AnExampleIsValidUnlessAValueIsOutsideTheContract()
    {
        var exchange = new ExampleExchange(
            new ExampleRequest(new ExampleParameters(new Dictionary<string, ExampleValue>()), null),
            new ExampleResponse("200", null));
        var body = new ValuePath("response.body");

        Assert.True(new Example(
            new ExampleKey(Order, new ExampleName("nominal")),
            ExampleLabel.Of(Technique.Nominal),
            exchange,
            new ValueTraces([], [new ValueNote(body, "NoRequiredField")])).IsValid());
        Assert.False(new Example(
            new ExampleKey(Order, new ExampleName("x")),
            ExampleLabel.Of(new ScenarioTrace(new ScenarioReference(Feature, "x"), LinkOrigin.Tag)),
            exchange,
            new ValueTraces([], [new ValueNote(body, "NoRequiredField"), new ValueNote(body, "OutsideContract")])).IsValid());
    }

    private static List<Example> Design(ScenarioLink link) =>
        ScenarioExampleDesigner.Design(Contract(), new ScenarioCoverage([link], [], []), Resolution).Stream().ToList();

    private static ScenarioLink Link(Scenario scenario, OperationKey operation, LinkOrigin origin, IReadOnlyDictionary<string, string> captured) =>
        new(scenario, operation, origin, captured);

    private static Scenario Outline(string name, params OrderedDictionary<string, string>[] rows) =>
        Scenario.Of(Feature, name, [], [], new ScenarioRows(rows));

    private static OrderedDictionary<string, string> Row(string name, string size) =>
        new() { ["name"] = name, ["size"] = size };

    private static OrderedDictionary<string, string> Cells(IReadOnlyDictionary<string, string> cells) => new(cells);

    private static ValueTrace Trace(Example example, string path) =>
        example.Values().Values.FirstOrDefault(trace => trace.Path.Text == path)
            ?? throw new Xunit.Sdk.XunitException(path + " : " + example.Values());

    private static ValueField Field(string name, SchemaType type) =>
        new(
            Order,
            ValuePath.RequestBody().Property(name),
            name,
            new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(type, SchemaMembers.None())),
            null);

    private static SchemaSpecification Scalar(string type) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()));

    /// <summary>Reading a pastry by a name that follows <c>^[A-Z]</c>, ordering one whose size follows <c>^(S|M|L)$</c> and whose note declares <c>merci</c>.</summary>
    private static RestContract Contract()
    {
        var fields = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Scalar("string"),
            ["size"] = new SchemaSpecification(
                DeclaredValues.None(),
                new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
                new SchemaConstraints(NumericRange.None(), "^(S|M|L)$")),
            ["quantity"] = Scalar("string"),
            ["note"] = new SchemaSpecification(
                new DeclaredValues(new ExampleValue("\"merci\""), EnumeratedValues.None()),
                new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())),
        };
        var order = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields), null)));
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = new SchemaSpecification(
                DeclaredValues.None(),
                new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
                new SchemaConstraints(NumericRange.None(), "^[A-Z]")),
        };
        var created = new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)]);
        return Contract(
            new ContractOperation(
                Read,
                new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), null), created)),
            new ContractOperation(
                Order,
                new OperationSpecification(new RequestSpecification(ParameterSpecifications.None(), order), created)));
    }

    private static RestContract Contract(params ContractOperation[] operations) =>
        new(
            ApiIdentity.Of("Pastry Orders", "1.0"),
            new ContractPaths(new ContractOperations(operations), new UnresolvedReferences([])));
}
