using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The branches of the field comparison the Gherkin does not reach: path and query values, a status read by its
/// range or <c>default</c>, a declared header, and the names counted beyond the bounds.
/// </summary>
public sealed class ComparedCallsTests
{
    private static readonly MediaType Json = new("application/json");
    private const string Order = "{\"customer\":{\"id\":\"C-1\",\"email\":\"lea@example.com\"}}";
    private const string Answer = "{\"status\":\"PAID\"}";
    private const string Divergent = "{\"customer\":{\"id\":7,\"email\":\"lea@example.com\"}}";

    [Fact]
    public void EachRuleFindsItsDivergenceInTheOrderOfTheCall()
    {
        var found = Divergences(Compare(Call(
            "POST", "/shops/abc/orders", "page=x&debug=1",
            "{\"customer\":{\"id\":7},\"tags\":{},\"total\":101,\"size\":\"XL\",\"count\":1.0,\"extra\":null}", 201,
            "{\"status\":null}", "x-request-id", "content-type", "x-order-version", "Access-Control-Allow-Origin")));

        Assert.Equal(
            [
                "request path shopId value-outside-type 1/1", "request query page value-outside-type 1/1",
                "request body customer.id value-outside-type 1/1", "request body customer.email required-field-absent 1/1",
                "request body tags value-outside-type 1/1", "request body total value-outside-bounds 1/1",
                "request body size value-outside-enum 1/1", "request body extra field-not-declared 1/1",
                "201 header x-request-id header-not-declared 1/1", "201 body status value-outside-type 1/1",
            ],
            found);
    }

    [Fact]
    public void AStatusIsDeclaredByItsCodeItsRangeOrDefaultAndTheFieldsOfAnUndeclaredOneAreNotJudged()
    {
        var found = Divergences(Compare(
            Call("POST", "/shops/1/orders", "", Order, 409, "{}", "x-refusal"),
            Call("POST", "/shops/1/orders", "", Order, 500, "{\"status\":1}", "x-request-id"),
            Call("DELETE", "/shops/1", "", "", 503, "", "x-request-id")));

        Assert.Equal(["500 status  status-not-declared 1/2", "503 header x-request-id header-not-declared 1/1"], found);
    }

    [Fact]
    public void AQueryValueIsReadAsItsParameterTypeReadsItAndItsValueIsNeverNamed()
    {
        var divergences = Compare(
            Call("POST", "/shops/1/orders", "shopId=2&sort=up&page=3", Order, 201, Answer),
            Call("POST", "/shops/1/orders", "sort=desc", Order, 201, Answer));

        Assert.Equal(["request query sort value-outside-enum 1/2"], Divergences(divergences));
        var tally = divergences.Operations[0].Tally.Divergences()[0].Tally;
        Assert.Equal((0, 1), (tally.Values().Count, tally.WithheldValues()));
    }

    [Fact]
    public void NamesThatAreNotPlainOrLookLikeASecretAndNamesBeyondTheBoundsAreCountedNeverListed()
    {
        var members = string.Join(",", Enumerable.Range(1, ObservedObject.MostMembers + 4).Select(index => "\"m" + index + "\":1"));
        string[] headers = ["ghp_0123456789abcdefghijABCDEFGHIJ012345", .. Enumerable.Range(1, CallComparison.MostNames + 1).Select(index => "x-h" + index)];

        var tally = Compare(Call(
            "POST", "/shops/1/orders", "q1=1&a%20b=1",
            "{\"customer\":{\"id\":\"C-1\",\"email\":\"e\",\"" + new string('n', 65) + "\":1}," + members + "}", 201, Answer, headers))
            .Operations[0].Tally;

        Assert.Equal(
            (FoundDivergences.MostListed, ObservedObject.MostMembers - 1 + CallComparison.MostNames - 1 - FoundDivergences.MostListed, 1 + 5 + 1 + 2),
            (tally.Divergences().Count, tally.Unlisted(), tally.UnnamedFields()));
        Assert.Equal(DivergenceImpact.NonBreaking, tally.Impact());
    }

    [Fact]
    public void ABodyOfTheLargestLengthIsReadOneCharacterMoreIsCountedUnread()
    {
        var largest = Padded(ObservedObject.Largest);

        var tally = Compare(
            Call("POST", "/shops/1/orders", "", largest, 201, Answer),
            Call("POST", "/shops/1/orders", "", Padded(ObservedObject.Largest + 1), 201, Answer)).Operations[0].Tally;

        Assert.Equal(ObservedObject.Largest, largest.Length);
        Assert.Equal(1, tally.UnreadCalls());
    }

    [Fact]
    public void ABodyThatIsAnArrayOrAScalarIsNoObjectNothingIsReadNorCountedUnread()
    {
        var divergences = Compare(
            Call("POST", "/shops/1/orders", "", "[1,2]", 201, Answer), Call("POST", "/shops/1/orders", "", "42", 201, Answer),
            Call("POST", "/shops/1/orders", "", Divergent, 201, Answer));

        Assert.Equal(0, divergences.Operations[0].Tally.UnreadCalls());
        Assert.Equal(["request body customer.id value-outside-type 1/1"], Divergences(divergences));
    }

    [Theory]
    [InlineData("{\"customer\":")]
    [InlineData("{\"customer\":{\"id\":\"C-1\"")]
    [InlineData("{\"customer\" ")]
    public void ABodyThatDoesNotCloseIsCountedUnreadTheRestOfItsCallStillCompared(string body)
    {
        var divergences = Compare(Call("POST", "/shops/1/orders", "page=x", body, 201, Answer));

        Assert.Equal(1, divergences.Operations[0].Tally.UnreadCalls());
        Assert.Equal(["request query page value-outside-type 1/1"], Divergences(divergences));
    }

    [Fact]
    public void ABodyIsJudgedDownToItsDeepestLevelNeverDeeper()
    {
        // Every level declares an integer v and the next level in a; the body nests one level more than the walk reads,
        // each v given a text.
        var levels = BodyComparison.Deepest + 1;
        var schema = Schemas.Object("v", Schemas.Scalar("integer"));
        var body = "{\"v\":\"x\"}";
        foreach (var _ in Enumerable.Range(1, levels - 1))
        {
            schema = Schemas.Object("v", Schemas.Scalar("integer"), "a", schema);
            body = "{\"v\":\"x\",\"a\":" + body + "}";
        }

        var contract = new RestContract(ApiIdentity.Of("Shop API", "1.0"), new ContractPaths(
            new ContractOperations([Operation("POST /depths", [], schema, [Response("201", Schemas.Object())], new DeclaredHeaders(new Dictionary<string, IReadOnlyList<string>>()))]),
            new UnresolvedReferences([])));
        var divergences = new ComparedCalls([Call("POST", "/depths", "", body, 201, "{}")]).Compare(contract, new PathDecisions([]));

        var found = Divergences(divergences);
        Assert.Contains("request body " + string.Join(".", Enumerable.Repeat("a", BodyComparison.Deepest - 1).Append("v")) + " value-outside-type 1/1", found);
        Assert.Equal(BodyComparison.Deepest, found.Count);
    }

    private static string Padded(int length)
    {
        var start = Order[..^1] + ",\"pad\":\"";
        return start + new string('x', length - start.Length - 2) + "\"}";
    }

    private static ContractDivergences Compare(params ComparedCall[] calls)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["shopId"] = Schemas.Scalar("integer"),
            ["page"] = Schemas.Scalar("integer"),
            ["sort"] = Schemas.Enumerated("string", "\"asc\"", "\"desc\""),
        };
        var customer = Required(
            Schemas.Object("id", Schemas.Scalar("string"), "email", new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(new SchemaType("string", "email"), SchemaMembers.None()))),
            "id", "email");
        var order = Required(
            Schemas.Object(
                "customer", customer,
                "tags", Schemas.Array(Schemas.Scalar("string")),
                "total", Schemas.Bounded("number", Schemas.Inclusive("0"), Schemas.Inclusive("100")),
                "size", Schemas.Enumerated("string", "\"S\"", "\"M\""),
                "count", Schemas.Enumerated("number", "1")),
            "customer");
        var answer = Schemas.Object("status", Schemas.Enumerated("string", "\"PENDING\"", "\"PAID\""));
        var none = new DeclaredHeaders(new Dictionary<string, IReadOnlyList<string>>());
        var contract = new RestContract(ApiIdentity.Of("Shop API", "1.0"), new ContractPaths(
            new ContractOperations(
            [
                Operation("GET /shops/{shopId}", parameters, Schemas.Object(), [Response("200", answer)], none),
                Operation(
                    "POST /shops/{shopId}/orders", parameters, order, [Response("201", answer), ContentResponse.Of("4XX", null)],
                    new DeclaredHeaders(new Dictionary<string, IReadOnlyList<string>> { ["201"] = ["X-Order-Version"], ["4XX"] = ["x-refusal"] })),
                Operation("DELETE /shops/{shopId}", parameters, Schemas.Object(), [ContentResponse.Of("default", null)], none),
            ]),
            new UnresolvedReferences([])));
        return new ComparedCalls(calls).Compare(contract, new PathDecisions([]));
    }

    private static SchemaSpecification Required(SchemaSpecification schema, params string[] names)
    {
        var properties = schema.Structure.Members.Properties;
        return new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(
            SchemaType.Of("object"),
            new SchemaMembers(new Properties(properties.Names().Select(name => KeyValuePair.Create(name, properties.Schema(name)!)), names), null)));
    }

    private static ContractOperation Operation(
        string key, OrderedDictionary<string, SchemaSpecification> parameters, SchemaSpecification body, ResponseSpecification[] responses, DeclaredHeaders headers) =>
        new(new OperationKey(key), new OperationSpecification(
            new RequestSpecification(new ParameterSpecifications(parameters), body), new ResponseSpecifications(responses, headers)));

    private static ResponseSpecification Response(string status, SchemaSpecification schema) =>
        ContentResponse.Of(status, new DeclaredContent(Json, new BodySpecification(schema, DeclaredExamples.None())));

    private static ComparedCall Call(string method, string path, string query, string body, int status, string answer, params string[] headers) =>
        new(
            new ObservedCall(
                new ObservedRequest(new CallTarget(method, path), new ObservedInput(query, Body(body))),
                new ObservedResponse(status.ToString(System.Globalization.CultureInfo.InvariantCulture), Body(answer))),
            new CallTrail(null, [.. headers]));

    private static ObservedBody? Body(string content) => content.Length == 0 ? null : new ObservedBody(content, Json);

    private static IReadOnlyList<string> Divergences(ContractDivergences divergences) =>
    [
        .. from operation in divergences.Operations
           from divergence in operation.Tally.Divergences()
           select string.Join(
               " ",
               divergence.Key.Place.Part,
               divergence.Key.Place.Field.Location.Identifier(),
               divergence.Key.Place.Field.Path(),
               divergence.Key.Rule.Identifier(),
               divergence.Tally.Calls() + "/" + operation.Tally.Of(divergence)),
    ];
}
