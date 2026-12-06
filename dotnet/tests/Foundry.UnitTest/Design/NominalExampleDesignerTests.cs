using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Value resolution order of the nominal example (PRD §9, rank 1) and choice of its response: branches no scenario of
/// story #23 reaches, since its contracts declare an example for every response. Port of NominalExampleDesignerTest.java
/// (an example's technique is written with its text, <c>nominal</c>, where Java wrote the enum name).
/// </summary>
public sealed class NominalExampleDesignerTests
{
    private static readonly OperationKey ReadPastry = new("GET /pastry/{name}");
    private static readonly MediaType Json = new("application/json");
    private static readonly RequestSpecification NoRequest = new(ParameterSpecifications.None(), null);
    private static readonly ValueResolution Complete = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete,
        ValueLanguage.French, new SeededDrawSource());

    public static TheoryData<string, SchemaSpecification?, DeclaredExamples, string?> ResponseBodies()
    {
        var name = Leaf("string", "\"Millefeuille\"");
        var size = Leaf("string", null, "\"S\"", "\"M\"");
        // No rank resolves a text whose pattern cannot be read: a free text would be guessed (GuessedTextsTests).
        var unknown = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), "(unclosed"));
        var properties = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = name,
            ["size"] = size,
            ["comment"] = unknown,
            ["we\"ird\\"] = name,
        };
        var pastry = new SchemaSpecification(DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, ["name"]), null)));
        return new TheoryData<string, SchemaSpecification?, DeclaredExamples, string?>
        {
            { "declared example first", pastry, Declared("{\"name\":\"Eclair\"}"), "{\"name\":\"Eclair\"}" },
            { "schema example", name, DeclaredExamples.None(), "\"Millefeuille\"" },
            { "first enumerated value", size, DeclaredExamples.None(), "\"S\"" },
            {
                "schema example before the first enumerated value",
                new SchemaSpecification(
                    new DeclaredValues(new ExampleValue("\"M\""), new EnumeratedValues([new ExampleValue("\"S\""), new ExampleValue("\"M\"")])),
                    new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())),
                DeclaredExamples.None(), "\"M\""
            },
            {
                "object of its resolved properties", pastry, DeclaredExamples.None(),
                "{\"name\":\"Millefeuille\",\"size\":\"S\",\"we\\\"ird\\\\\":\"Millefeuille\"}"
            },
            { "array of its item", Schemas.Array(size), DeclaredExamples.None(), "[\"S\"]" },
            { "empty array when its item has no value", Schemas.Array(unknown), DeclaredExamples.None(), "[]" },
            {
                "empty array without item",
                new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("array"), SchemaMembers.None())),
                DeclaredExamples.None(), "[]"
            },
            { "no body when nothing resolves", unknown, DeclaredExamples.None(), null },
            { "no body without schema", null, DeclaredExamples.None(), null },
            { "declared example alone without schema", null, Declared("{\"name\":\"Eclair\"}"), "{\"name\":\"Eclair\"}" },
        };
    }

    [Theory]
    [MemberData(nameof(ResponseBodies))]
    public void ResolvesTheResponseBodyInTheOrderOfPrdRankOne(string rule, SchemaSpecification? schema, DeclaredExamples declared, string? expectedBody)
    {
        Assert.NotNull(rule);
        var operation = Operation(ReadPastry, NoRequest,
            new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(schema, declared))));

        var payload = OnlyExample(operation).Response().Payload;

        Assert.Equal(Json, payload?.MediaType);
        Assert.Equal(expectedBody is null ? null : new ExampleValue(expectedBody), payload?.Body);
    }

    [Fact]
    public void ADeclaredExampleWithoutSchemaIsTracedToTheContract()
    {
        var operation = Operation(ReadPastry, NoRequest, new ResponseSpecification("200",
            new DeclaredContent(Json, new BodySpecification(null, Declared("{\"name\":\"Eclair\"}")))));

        Assert.Equal(
            [new ValueTrace(new ValuePath("response.body"), new ExampleValue("{\"name\":\"Eclair\"}"), ValueOrigin.Contract())],
            OnlyExample(operation).Values().Values);
    }

    [Fact]
    public void HasNoPayloadWhenTheResponseDeclaresNoContent()
    {
        var operation = Operation(ReadPastry, NoRequest, new ResponseSpecification("204", (DeclaredContent?)null));

        Assert.Equal(new ExampleResponse("204", null), OnlyExample(operation).Response());
    }

    [Fact]
    public void ResolvesAnObjectWithoutPropertiesToAnEmptyObject()
    {
        var empty = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None()));
        var operation = Operation(ReadPastry, NoRequest, new ResponseSpecification("200",
            new DeclaredContent(Json, new BodySpecification(empty, DeclaredExamples.None()))));

        var payload = OnlyExample(operation).Response().Payload;

        Assert.Equal(new ExampleValue("{}"), payload?.Body);
    }

    public static TheoryData<string[], string[]> NominalResponses() => new()
    {
        { ["404", "201", "200"], ["201"] },
        { ["default", "204"], ["204"] },
        { ["400", "500"], [] },
    };

    [Theory]
    [MemberData(nameof(NominalResponses))]
    public void TakesTheFirstDeclaredSuccessResponse(string[] declaredStatuses, string[] nominalStatuses)
    {
        var operation = Operation(ReadPastry, NoRequest,
            [.. declaredStatuses.Select(status => new ResponseSpecification(status, (DeclaredContent?)null))]);

        var statuses = Design(Contract(operation)).Examples.Stream().Select(example => example.Response().Status).ToList();

        Assert.Equal(nominalStatuses, statuses);
    }

    [Fact]
    public void NamesEachExampleAfterItsOperationAndTechnique()
    {
        var listPastries = new OperationKey("GET /pastry");

        var names = Design(Contract(
                Operation(listPastries, NoRequest, new ResponseSpecification("200", (DeclaredContent?)null)),
                Operation(ReadPastry, NoRequest, new ResponseSpecification("200", (DeclaredContent?)null))))
            .Examples.Stream()
            .Select(example => example.Operation().Value + " " + example.Technique().Text + " " + example.Name()).ToList();

        Assert.Equal(["GET /pastry nominal nominal", "GET /pastry/{name} nominal nominal"], names);
    }

    [Fact]
    public void ResolvesTheRequestParametersAndBodyLikeTheResponse()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Leaf("string", "\"Millefeuille\""),
            ["unknown"] = Leaf("string", null),
            ["size"] = Leaf("string", null, "\"L\""),
        };
        var operation = Operation(new OperationKey("PATCH /pastry/{name}"),
            new RequestSpecification(new ParameterSpecifications(parameters), Leaf("object", "{\"price\":4.6}")),
            new ResponseSpecification("200", (DeclaredContent?)null));

        var request = OnlyExample(operation).Request();

        var resolved = new List<string>();
        request.Parameters.ForEach((name, value) => resolved.Add(name + "=" + value.Json));
        Assert.Equal(["name=\"Millefeuille\"", "size=\"L\""], resolved);
        Assert.False(request.Parameters.IsEmpty());
        Assert.True(OnlyExample(Operation(ReadPastry, NoRequest, new ResponseSpecification("200", (DeclaredContent?)null)))
            .Request().Parameters.IsEmpty());
        Assert.Equal(new ExampleValue("{\"price\":4.6}"), request.Body);
    }

    [Fact]
    public void ARequiredOnlyExampleKeepsTheRequiredMembersOfTheObjectExampleTheContractDeclares()
    {
        var properties = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Leaf("string", null),
            ["price"] = Leaf("number", null),
            ["description"] = Leaf("string", null),
        };
        var pastry = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("{\"name\":\"Eclair\",\"price\":2.5,\"description\":\"x\"}"), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, ["name", "price"]), null)));
        var operation = Operation(new OperationKey("PATCH /pastry/{name}"),
            new RequestSpecification(ParameterSpecifications.None(), pastry), new ResponseSpecification("200", (DeclaredContent?)null));

        var example = Design(Contract(operation), RequiredOnly).Examples.Stream().First();

        Assert.Equal(new ExampleValue("{\"name\":\"Eclair\",\"price\":2.5}"), example.Request().Body);
        Assert.Equal(
            [
                new ValueTrace(ValuePath.RequestBody().Property("name"), new ExampleValue("\"Eclair\""), ValueOrigin.Contract()),
                new ValueTrace(ValuePath.RequestBody().Property("price"), new ExampleValue("2.5"), ValueOrigin.Contract()),
            ],
            example.Values().Values);
    }

    [Fact]
    public void ARequiredOnlyExampleKeepsEachElementOfTheArrayExampleTheContractDeclares()
    {
        var sizes = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("[\"S\",\"L\"]"), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("array"), new SchemaMembers(Properties.None(), Leaf("string", null))));
        var operation = Operation(new OperationKey("PUT /sizes"),
            new RequestSpecification(ParameterSpecifications.None(), sizes), new ResponseSpecification("200", (DeclaredContent?)null));

        var example = Design(Contract(operation), RequiredOnly).Examples.Stream().First();

        Assert.Equal(new ExampleValue("[\"S\",\"L\"]"), example.Request().Body);
    }

    [Fact]
    public void ARequiredOnlyExampleTakesEachMemberFromTheDeclaredExampleBeforeTheSchemaExampleOfTheMember()
    {
        var properties = new OrderedDictionary<string, SchemaSpecification> { ["name"] = Leaf("string", "\"Millefeuille\"") };
        var pastry = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("{\"name\":\"Eclair\"}"), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, ["name"]), null)));

        var example = RequiredOnlyRequest(pastry);

        Assert.Equal(new ExampleValue("{\"name\":\"Eclair\"}"), example.Request().Body);
    }

    [Fact]
    public void ARequiredOnlyObjectInsideAnObjectTakesItsMembersFromTheEnclosingExample()
    {
        var addressProperties = new OrderedDictionary<string, SchemaSpecification>
        {
            ["city"] = Leaf("string", null),
            ["zip"] = Leaf("string", null),
        };
        var properties = new OrderedDictionary<string, SchemaSpecification>
        {
            ["address"] = new SchemaSpecification(
                DeclaredValues.None(),
                new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(addressProperties, ["city"]), null))),
        };
        var pastry = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("{\"address\":{\"city\":\"Lille\",\"zip\":\"59000\"}}"), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, ["address"]), null)));

        var example = RequiredOnlyRequest(pastry);

        Assert.Equal(new ExampleValue("{\"address\":{\"city\":\"Lille\"}}"), example.Request().Body);
    }

    [Fact]
    public void ARequiredOnlyArrayOfAnItemSchemaTracesEachElementOfItsDeclaredExample()
    {
        var sizes = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("[\"S\",\"L\"]"), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("array"), new SchemaMembers(Properties.None(), Leaf("string", null))));

        var example = RequiredOnlyRequest(sizes);

        Assert.Equal(
            [
                new ValueTrace(ValuePath.RequestBody().Element(0), new ExampleValue("\"S\""), ValueOrigin.Contract()),
                new ValueTrace(ValuePath.RequestBody().Element(1), new ExampleValue("\"L\""), ValueOrigin.Contract()),
            ],
            example.Values().Values);
    }

    [Fact]
    public void ARequiredOnlyArrayWithoutItemSchemaKeepsItsDeclaredExampleWhole()
    {
        var sizes = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("[\"S\",\"L\"]"), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("array"), SchemaMembers.None()));

        var example = RequiredOnlyRequest(sizes);

        Assert.Equal(new ExampleValue("[\"S\",\"L\"]"), example.Request().Body);
        Assert.Equal([ValuePath.RequestBody()], example.Values().Values.Select(trace => trace.Path));
    }

    [Fact]
    public void AResponseWithoutSchemaNorExampleHoldsNoValueAndLeavesNoTrace()
    {
        var operation = Operation(ReadPastry, NoRequest,
            new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(null, DeclaredExamples.None()))));

        var example = OnlyExample(operation);

        Assert.Null(example.Response().Payload?.Body);
        Assert.Empty(example.Values().Values);
    }

    private static Example RequiredOnlyRequest(SchemaSpecification body) =>
        Design(
            Contract(Operation(new OperationKey("PUT /pastries"), new RequestSpecification(ParameterSpecifications.None(), body), new ResponseSpecification("200", (DeclaredContent?)null))),
            RequiredOnly).Examples.Stream().First();

    private static readonly ValueResolution RequiredOnly = ValueResolution.Of(new Seed("4211"), ExamplesMode.RequiredOnly,
        ValueLanguage.French, new SeededDrawSource());

    private static ExampleDesign Design(RestContract contract, ValueResolution? resolution = null) =>
        Run(new NominalExampleDesigner(), contract, resolution ?? Complete);

    private static ExampleDesign Run<T>(T technique, RestContract contract, ValueResolution resolution)
        where T : IExampleTechnique =>
        technique.Design(contract, resolution);

    private static Example OnlyExample(ContractOperation operation) => Design(Contract(operation)).Examples.Stream().First();

    private static RestContract Contract(params ContractOperation[] operations) =>
        new(ApiIdentity.Of("API Pastry", "2.0"), new ContractPaths(new ContractOperations(operations), new UnresolvedReferences([])));

    private static ContractOperation Operation(OperationKey key, RequestSpecification request, params ResponseSpecification[] responses) =>
        new(key, new OperationSpecification(request, new ResponseSpecifications(responses)));

    private static DeclaredExamples Declared(string example) =>
        new(new OrderedDictionary<string, ExampleValue>
        {
            ["example"] = new ExampleValue(example),
            ["other"] = new ExampleValue("{\"name\":\"Tartelette\"}"),
        });

    private static SchemaSpecification Leaf(string type, string? example, params string[] enumeration) =>
        new(new DeclaredValues(example is null ? null : new ExampleValue(example),
                new EnumeratedValues(enumeration.Select(json => new ExampleValue(json)))),
            new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()));
}
