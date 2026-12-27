using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The examples of one operation hold together (E1.2, E1.8, PRD §5): a response field reuses the value its request gave
/// the field of the same name, and each example of an operation takes its own path parameters, the key Microcks
/// dispatches on, even where no source of PRD §9 gives one. Each value is written <c>path=json origin</c>.
/// </summary>
public sealed class ExampleCoherenceTests
{
    private static readonly Seed Seed = new("4211");
    private static readonly MediaType Json = new("application/json");
    private static readonly OperationKey Read = new("GET /pastry/{name}");
    private static readonly OperationKey Change = new("PATCH /pastry/{name}");
    private static readonly SchemaSpecification Millefeuille = Schemas.WithExample("string", null, "\"Millefeuille\"");
    private static readonly SchemaSpecification Pastry = Schemas.Object(
        "name", Schemas.Scalar("string"), "price", Schemas.Bounded("number", Schemas.Inclusive("0.01"), Schemas.Inclusive("999.99")));

    [Fact]
    public void AResponseFieldReusesThePathParameterOfTheSameName()
    {
        var read = Operation(Read, new RequestSpecification(Name(Millefeuille), null));

        var nominal = OnlyExample(new NominalExampleDesigner(), read, Resolution(["Eclair"]));

        Assert.Equal(
            [
                "request.parameters.name=\"Millefeuille\" contract", "response.body.name=\"Millefeuille\" contract",
                "response.body.price=4.4 contract",
            ],
            Traces(nominal));
    }

    [Fact]
    public void AResponseFieldReusesTheBodyFieldOfTheSameNameBeforeTheParameter()
    {
        var change = Operation(Change, new RequestSpecification(Name(Millefeuille), Schemas.Object("name", Schemas.Scalar("string"))));

        var nominal = OnlyExample(new NominalExampleDesigner(), change, Resolution(["Eclair"]));

        Assert.Equal(
            [
                "request.parameters.name=\"Millefeuille\" contract", "request.body.name=\"Eclair\" dictionary pastry-names.csv",
                "response.body.name=\"Eclair\" dictionary pastry-names.csv", "response.body.price=4.4 contract",
            ],
            Traces(nominal));
    }

    [Fact]
    public void AResponseFieldReusesTheValueATechniqueSets()
    {
        var change = Operation(Change, new RequestSpecification(Name(Millefeuille), Pastry));
        var boundaries = new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1());

        var examples = boundaries.Design(change, Resolution(["Eclair"])).Examples.Stream().ToList();

        Assert.Equal("response.body.price=0.01 technique boundary.values v1", Traces(examples[0])[^1]);
    }

    [Fact]
    public void EachExampleOfAnOperationTakesItsOwnPathParameterFromTheDictionaryThenNumbered()
    {
        var change = Operation(Change, new RequestSpecification(Name(Millefeuille), Pastry));
        var designer = WithBoundaries();
        var resolution = Resolution(["Millefeuille", "Eclair"]);

        var names = PathNames(designer.Design(Contract(change), resolution));

        Assert.Equal(["\"Millefeuille\" contract", "\"Eclair\" dictionary pastry-names.csv", "\"Millefeuille-2\" dispatch key"], names);
        Assert.Equal(names, PathNames(designer.Design(Contract(change), resolution)));
    }

    [Fact]
    public void AnEnumeratedPathParameterTakesTheNextValueTheContractEnumeratesThenSharesItsKey()
    {
        var kinds = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"A\""), new ExampleValue("\"B\"")])),
            new SchemaStructure(new SchemaType("string", null), SchemaMembers.None()));
        var change = Operation(Change, new RequestSpecification(Name(kinds), Pastry));
        var designer = WithBoundaries();

        var names = PathNames(designer.Design(Contract(change), Resolution([])));

        Assert.Equal(["\"A\" contract", "\"B\" contract", "\"A\" contract"], names);
    }

    [Fact]
    public void ARequiredPathParameterNoSourceGivesIsNamedAfterItself()
    {
        var read = Operation(Read, new RequestSpecification(Name(Schemas.Scalar("string")), null));

        var names = PathNames(new ExampleDesigner([new NominalExampleDesigner()]).Design(Contract(read), Resolution([])));

        Assert.Equal(["\"name-1\" dispatch key"], names);
    }

    [Fact]
    public void ANumberedPathParameterCountsFromOne()
    {
        var order = new OperationKey("GET /orders/{id}");
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["id"] = Schemas.WithExample("integer", null, "2") };
        var read = new ContractOperation(order,
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters),
                    Schemas.Object("quantity", Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("2")))),
                new ResponseSpecifications([ContentResponse.Of("200", null)])));
        var designer = WithBoundaries();

        var ids = designer.Design(Contract(read), Resolution([])).Examples.Stream()
            .Select(example => Parameter(example, "id")).ToList();

        Assert.Equal(["2", "1", "3"], ids);
    }

    [Fact]
    public void ABooleanPathParameterKeepsItsOnlyValue()
    {
        var flag = new OperationKey("PUT /flags/{on}");
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["on"] = Schemas.WithExample("boolean", null, "true") };
        var put = new ContractOperation(flag,
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters),
                    Schemas.Object("quantity", Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("2")))),
                new ResponseSpecifications([ContentResponse.Of("200", null)])));
        var designer = WithBoundaries();

        var values = designer.Design(Contract(put), Resolution([])).Examples.Stream()
            .Select(example => Parameter(example, "on")).ToList();

        Assert.Equal(["true", "true", "true"], values);
    }

    [Fact]
    public void TheValuesATechniqueSetsOnAPathParameterAreTakenBeforeTheOtherExamplesNumberTheirs()
    {
        var ids = OrderIds(Identifier("1", "10"));

        Assert.Equal(["2", "1", "0", "10", "11", "3", "4", "5", "6"], ids);
    }

    [Fact]
    public void APathParameterWithoutAcceptedValueLeftKeepsItsResolvedValue()
    {
        var ids = OrderIds(Identifier("1", "2"));

        Assert.Equal(["2", "1", "0", "2", "3", "2", "2", "2", "2"], ids);
    }

    [Fact]
    public void AResponseFieldReusesTheRequestValueOnlyWhenItsSchemaAcceptsIt()
    {
        var item = new OperationKey("GET /items/{id}");
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["id"] = Schemas.WithExample("string", null, "\"abc\"") };
        var response = Schemas.Object("id", Schemas.WithExample("integer", null, "7"));
        var read = new ContractOperation(item, new OperationSpecification(
            new RequestSpecification(new ParameterSpecifications(parameters), null),
            new ResponseSpecifications([ContentResponse.Of("200",
                new DeclaredContent(Json, new BodySpecification(response, DeclaredExamples.None())))])));

        var nominal = OnlyExample(new NominalExampleDesigner(), read, Resolution([]));

        Assert.Equal(["request.parameters.id=\"abc\" contract", "response.body.id=7 contract"], Traces(nominal));
    }

    [Fact]
    public void APathParameterWithoutAnotherAcceptedValueSharesItsKey()
    {
        var onlyA = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"A\"")])),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

        Assert.Equal(["\"A\"", "\"A\"", "\"A\""], KeysOf(onlyA));
        Assert.Equal(["\"A\"", "\"A\"", "\"A\""], KeysOf(Schemas.Patterned("^A$", null)));
        Assert.Equal(["\"A\"", "\"A\"", "\"A\""], KeysOf(Schemas.Patterned("^A(?=$)$", "\"A\"")));
    }

    [Fact]
    public void APathParameterItsSchemaRefusesNumberedIsDrawnAgainFromTheSameSeed()
    {
        const string uuid = "\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23\"";
        var identifiers = Schemas.WithExample("string", "uuid", uuid);
        var claims = Schemas.Patterned("^CL-[0-9]{1,6}$", "\"CL-1\"");

        Assert.Equal(uuid, KeysOf(identifiers)[0]);
        Assert.Equal(3, KeysOf(identifiers).Distinct().Count());
        Assert.All(KeysOf(identifiers), key => Assert.True(identifiers.Accepts(new ExampleValue(key)), key));
        Assert.Equal("\"CL-1\"", KeysOf(claims)[0]);
        Assert.Equal(3, KeysOf(claims).Distinct().Count());
        Assert.All(KeysOf(claims), key => Assert.True(claims.Accepts(new ExampleValue(key)), key));
        Assert.Equal(KeysOf(claims), KeysOf(claims));
    }

    [Fact]
    public void ANumberedPathParameterIsPreferredToOneDrawnAgain() =>
        Assert.Equal(["\"ORD-1\"", "\"ORD-1-2\"", "\"ORD-1-3\""], KeysOf(Schemas.Patterned("^ORD-[0-9]+", "\"ORD-1\"")));

    [Fact]
    public void AValueDrawnAgainIsTracedToTheGenerator()
    {
        var read = StatesOf(Schemas.Patterned("^CL-[0-9]{1,6}$", "\"CL-1\""), "name");

        var names = PathNames(WithStates().Design(Contract(read), Resolution([])));

        Assert.EndsWith(" contract", names[0], StringComparison.Ordinal);
        Assert.All(names.Skip(1), name => Assert.EndsWith(" generators.format v1", name, StringComparison.Ordinal));
    }

    [Fact]
    public void AnExampleItsBodyTellsApartKeepsTheKeyOfTheOthersWhenThePatternRefusesANumber()
    {
        var claim = Schemas.Patterned("^CL-[0-9]{1,6}$", "\"CL-1\"");
        var change = new ContractOperation(new OperationKey("PATCH /orders/{key}"),
            new OperationSpecification(
                new RequestSpecification(Key(claim), Schemas.Object("quantity", Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("9")))),
                new ResponseSpecifications([ContentResponse.Of("200", null)])));

        var examples = DesignWithBoundaries(change).Examples.Stream().ToList();

        var bodies = examples.Select(example => example.Request().Body!.Json).ToList();
        Assert.Equal(bodies.Count, bodies.Distinct().Count());
        Assert.All(examples, example => Assert.Equal("\"CL-1\"", Parameter(example, "key")));
    }

    [Fact]
    public void AKeyTheContractsNamedExampleServesIsDrawnAgainAndSharedByTheExamplesTheirBodyTellsApart()
    {
        var parameters = new ParameterSpecifications(
            new OrderedDictionary<string, SchemaSpecification> { ["key"] = Schemas.Patterned("^CL-[0-9]{1,6}$", "\"CL-1\"") },
            new Dictionary<string, IReadOnlyList<ExampleValue>> { ["key"] = [new ExampleValue("\"CL-1\"")] });
        var change = new ContractOperation(new OperationKey("PATCH /orders/{key}"),
            new OperationSpecification(
                new RequestSpecification(parameters, Schemas.Object("quantity", Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("9")))),
                new ResponseSpecifications([ContentResponse.Of("200", null)])));

        var keys = DesignWithBoundaries(change).Examples.Stream().Select(example => Parameter(example, "key")).ToList();

        Assert.NotEqual("\"CL-1\"", Assert.Single(keys.Distinct()));
    }

    [Fact]
    public void ADictionaryValueIsNeverReplacedByANumberAndItsCollisionIsNoted()
    {
        var read = StatesOf(Schemas.Scalar("string"), "name");

        var examples = WithStates().Design(Contract(read), Resolution(["Millefeuille", "Eclair"])).Examples.Stream().ToList();

        Assert.Equal(["\"Eclair\"", "\"Millefeuille\""], examples.Take(2).Select(example => Parameter(example, "name")).Order(StringComparer.Ordinal));
        Assert.Contains(Parameter(examples[2], "name"), examples.Take(2).Select(example => Parameter(example, "name")));
        Assert.All(examples.Take(2), example => Assert.Empty(example.Values().Notes));
        Assert.Equal([new ValueNote(ValuePath.Parameter("name"), "SharedIdentifier")], examples[2].Values().Notes);
    }

    /// <summary>The key of each example of <c>GET /orders/{key}</c>, that nothing but the key tells apart: nominal, then two states.</summary>
    private static List<string> KeysOf(SchemaSpecification key) =>
        [.. WithStates().Design(Contract(StatesOf(key, "key")), Resolution([])).Examples.Stream().Select(example => Parameter(example, "key"))];

    private static ContractOperation StatesOf(SchemaSpecification key, string name) =>
        new(new OperationKey("GET /orders/{" + name + "}"),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { [name] = key }), null),
                new ResponseSpecifications([ContentResponse.Of("200", new DeclaredContent(Json, new BodySpecification(
                    Schemas.Object("status", new SchemaSpecification(
                        new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"PAID\""), new ExampleValue("\"SHIPPED\"")])),
                        new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()))),
                    DeclaredExamples.None())))])));

    private static ParameterSpecifications Key(SchemaSpecification schema) =>
        new(new OrderedDictionary<string, SchemaSpecification> { ["key"] = schema });

    private static ExampleDesigner WithStates() => new([new NominalExampleDesigner(), new StateExampleDesigner()]);

    /// <summary>An integer identifier between the bounds, declaring the example 2.</summary>
    private static SchemaSpecification Identifier(string minimum, string maximum) =>
        new(new DeclaredValues(new ExampleValue("2"), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("integer"), SchemaMembers.None()),
            new SchemaConstraints(new NumericRange(Schemas.Inclusive(minimum), Schemas.Inclusive(maximum)), LengthRange.None(), null));

    /// <summary>
    /// The id of each example of <c>PATCH /orders/{id}</c>, nominal then boundary values, the quantity between 5 and 6,
    /// responses 200 and 400.
    /// </summary>
    private static List<string> OrderIds(SchemaSpecification id)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["id"] = id };
        var change = new ContractOperation(new OperationKey("PATCH /orders/{id}"), new OperationSpecification(
            new RequestSpecification(new ParameterSpecifications(parameters),
                Schemas.Object("quantity", Schemas.Bounded("integer", Schemas.Inclusive("5"), Schemas.Inclusive("6")))),
            new ResponseSpecifications(
                [ContentResponse.Of("200", null), ContentResponse.Of("400", null)])));
        return [.. DesignWithBoundaries(change).Examples.Stream().Select(example => Parameter(example, "id"))];
    }

    private static ExampleDesigner WithBoundaries() =>
        new([new NominalExampleDesigner(), new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1())]);

    private static ExampleDesign DesignWithBoundaries(ContractOperation operation) =>
        WithBoundaries().Design(Contract(operation), Resolution([]));

    private static ValueResolution Resolution(IReadOnlyList<string> pastryNames) =>
        ValueResolution.Of(Seed, ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource())
            .With(new TeamDictionaries(Seed, [new DictionaryFile("pastry-names.csv", "name", pastryNames)], new SeededDrawSource()));

    private static ParameterSpecifications Name(SchemaSpecification schema) =>
        new(new OrderedDictionary<string, SchemaSpecification> { ["name"] = schema });

    private static ContractOperation Operation(OperationKey key, RequestSpecification request)
    {
        var response = Schemas.Object("name", Schemas.Scalar("string"), "price", Schemas.WithExample("number", null, "4.4"));
        return new ContractOperation(key, new OperationSpecification(request, new ResponseSpecifications(
            [ContentResponse.Of("200", new DeclaredContent(Json, new BodySpecification(response, DeclaredExamples.None())))])));
    }

    private static RestContract Contract(params ContractOperation[] operations) =>
        new(ApiIdentity.Of("API Pastry", "2.0"), new ContractPaths(new ContractOperations(operations)));

    private static ExampleDesign Run<T>(T technique, ContractOperation operation, ValueResolution resolution)
        where T : IExampleTechnique =>
        technique.Design(Contract(operation), resolution);

    private static Example OnlyExample<T>(T technique, ContractOperation operation, ValueResolution resolution)
        where T : IExampleTechnique
    {
        var examples = Run(technique, operation, resolution).Examples.Stream().ToList();
        Assert.Single(examples);
        return examples[0];
    }

    private static List<string> Traces(Example example) =>
        [.. example.Values().Values.Select(trace => trace.Path.Text + "=" + trace.Value().Json + " " + trace.Origin().Source)];

    private static string Parameter(Example example, string name)
    {
        var values = new OrderedDictionary<string, string>();
        example.Request().Parameters.ForEach((parameter, value) => values[parameter] = value.Json);
        return values[name];
    }

    private static List<string> PathNames(ExampleDesign design) =>
        [.. design.Examples.Stream().SelectMany(example => example.Values().Values
            .Where(trace => trace.Path.Text == "request.parameters.name")
            .Select(trace => trace.Value().Json + " " + trace.Origin().Source))];
}
