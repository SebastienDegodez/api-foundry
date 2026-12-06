using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The OpenAPI 3.1 document consolidated from the calls of a flow (E2.4), over the rules and bounds
/// contract-from-traffic.feature does not reach: media types, statuses, query parameters, operations and methods. The
/// document is read one line per scalar. Behaviour of TrafficConsolidationTest.java.
/// </summary>
public sealed class TrafficConsolidationTests
{
    private const string Post = "paths > /orders > post > ";
    private static readonly NamingOrigin Person = new(NamingSource.Person, "karim");
    private static readonly MediaType Json = new("application/json");

    private readonly TrafficConsolidation consolidation = new("orders-svc", new HiddenParameters(["API_KEY"]));

    [Fact]
    public void TheDocumentNamesItsFlowAndItsAlgorithms() =>
        Assert.Equal(
            [
                "openapi: 3.1.0", "info > title: orders-svc", "info > version: 0.1.0",
                "info > description: Consolidated by Foundry from observed traffic (schema.inference v1, path.naming v2).", "paths: {}",
            ],
            FlatDocument.Lines(consolidation.Consolidate([]).Document));

    [Fact]
    public void ABodyThatIsNotJsonIsAString()
    {
        var call = Call("POST", "/orders", PatternStatus.Confirmed, "/orders", "", new ObservedBody("<order/>", new MediaType("application/xml; charset=utf-8")), "201", null);

        Assert.Equal(
            ["requestBody > required: true", "requestBody > content > application/xml > schema > type: string", "responses > 201 > description: Observed response"],
            FlatDocument.Under(consolidation.Consolidate([call]).Document, Post));
    }

    [Fact]
    public void AMediaTypeThatIsNotOneIsAnOctetStream()
    {
        var types = new[] { "text/<b>", "json", "a/" + new string('b', 126), "", "Application/JSON" }
            .Select(type => Call("POST", "/orders", PatternStatus.Confirmed, "/orders", "", new ObservedBody("1", new MediaType(type)), "201", null))
            .Select(call => FlatDocument.Under(consolidation.Consolidate([call]).Document, Post + "requestBody > content > ")[0]);

        Assert.Equal(
            [
                "application/octet-stream > schema > type: string", "application/octet-stream > schema > type: integer",
                "application/octet-stream > schema > type: string", "application/octet-stream > schema > type: string",
                "application/json > schema > type: integer",
            ],
            types);
    }

    [Fact]
    public void TheRequestBodyIsRequiredOnlyWhenEveryCallCarriesOne()
    {
        var document = consolidation.Consolidate([PostCall("{}", "{}"), Call("POST", "/orders", PatternStatus.Corrected, "/orders", "", null, "400", null)]).Document;

        Assert.Equal(
            [
                "requestBody > required: false", "requestBody > content > application/json > schema > type: object",
                "responses > 201 > description: Observed response", "responses > 201 > content > application/json > schema > type: object",
                "responses > 400 > description: Observed response",
            ],
            FlatDocument.Under(document, Post));
    }

    [Fact]
    public void AMemberSeenNullThenAsTextIsANullableStringNeverAConflict()
    {
        var consolidated = consolidation.Consolidate([PostCall("{\"note\":null}", "{}"), PostCall("{\"note\":\"ring twice\"}", "{}")]);

        Assert.Equal(["request note 2/2 string 1, null 1"], Fields(consolidated));
    }

    [Fact]
    public void AtMostTenStatusesInTheOrderTheyCameTheCallsOfTheOthersCounted()
    {
        var calls = Enumerable.Range(0, 13)
            .Select(index => Call("GET", "/orders", PatternStatus.Confirmed, "/orders", "", null, (200 + Math.Min(index, 11)).ToString(System.Globalization.CultureInfo.InvariantCulture), null))
            .ToList();

        var consolidated = consolidation.Consolidate(calls);

        Assert.Equal(
            Enumerable.Range(0, 10).Select(index => (200 + index) + " > description: Observed response"),
            FlatDocument.Under(consolidated.Document, "paths > /orders > get > responses > "));
        Assert.Equal(new Dictionary<Omission, int> { [Omission.Status] = 3 }, consolidated.Report.Omissions.Made());
    }

    [Fact]
    public void EachQueryParameterIsAStringRequiredWhenEveryCallCarriesItNeverACredential()
    {
        string longest = new('m', QueryTally.LongestName);
        var consolidated = consolidation.Consolidate(
        [
            Get("/orders/1", "page=1&api_key=k&API_KEY=s&q=a&sk_live_abc&C-1042=1"),
            Get("/orders/2", "page=2&=x&" + new string('n', QueryTally.LongestName + 1) + "=1&" + longest + "=1"),
        ]);

        Assert.Equal(
            [
                "[0] > name: orderId", "[0] > in: path", "[0] > required: true", "[0] > schema > type: string",
                "[1] > name: page", "[1] > in: query", "[1] > required: true", "[1] > schema > type: string",
                "[2] > name: q", "[2] > in: query", "[2] > required: false", "[2] > schema > type: string",
                "[3] > name: " + longest, "[3] > in: query", "[3] > required: false", "[3] > schema > type: string",
            ],
            FlatDocument.Under(consolidated.Document, "paths > /orders/{orderId} > get > parameters"));
        Assert.Equal(["query page 2/2 string 2", "query q 1/2 string 1", "query " + longest + " 1/2 string 1"], Fields(consolidated));
        Assert.Equal(new Dictionary<Omission, int> { [Omission.QueryName] = 3 }, consolidated.Report.Omissions.Made());
        Assert.DoesNotContain(FlatDocument.Lines(consolidated.Document), line => line.Contains("sk_live", StringComparison.Ordinal) || line.Contains("1042", StringComparison.Ordinal));
    }

    [Fact]
    public void AtMostFiftyQueryNamesPerOperation()
    {
        string query = string.Join("&", Enumerable.Range(0, QueryTally.Names + 1).Select(index => Name(index) + "=1"));

        var consolidated = consolidation.Consolidate([Get("/orders/1", query), Get("/orders/2", "aa=1&" + Name(QueryTally.Names) + "=1")]);

        Assert.Equal(QueryTally.Names, Fields(consolidated).Count);
        Assert.Equal("query aa 2/2 string 2", Fields(consolidated)[0]);
        Assert.Equal(2, consolidated.Report.Omissions.Count(Omission.QueryName));
    }

    [Fact]
    public void APatternStillProposedIsToConfirmAndLeftOutOfTheDocument()
    {
        var consolidated = consolidation.Consolidate(
        [
            Call("GET", "/orders/{id}", PatternStatus.Proposed, "/orders/1", "", null, "200", null),
            PostCall("{}", "{\"id\":\"O-1\"}"),
            Call("get", "/orders/{id}", PatternStatus.Proposed, "/orders/2", "", null, "200", null),
            Call("DELETE", "/orders", PatternStatus.Proposed, "/orders", "", null, "204", null),
        ]);

        Assert.Equal(
            [new PatternToConfirm(new TrafficOperation("GET", Pattern("/orders/{id}")), 2), new PatternToConfirm(new TrafficOperation("DELETE", Pattern("/orders")), 1)],
            consolidated.Report.Pending.ToConfirm);
        Assert.Equal(["/orders"], FlatDocument.Under(consolidated.Document, "paths > ").Select(line => line.Split(" > ")[0]).Distinct());
    }

    [Fact]
    public void TheMethodsOfOnePathAreOnePathItemInTheOrderTheyCame()
    {
        var consolidated = consolidation.Consolidate(
            [Get("/orders/1", ""), Call("delete", "/orders/{orderId}", PatternStatus.Confirmed, "/orders/1", "", null, "204", null)]);

        Assert.Equal(["get", "delete"], FlatDocument.Under(consolidated.Document, "paths > /orders/{orderId} > ").Select(line => line.Split(" > ")[0]).Distinct());
        Assert.Equal(
            ["GET /orders/{orderId} 1", "DELETE /orders/{orderId} 1"],
            consolidated.Report.Operations.Select(operation => operation.Operation.Method + " " + operation.Operation.Pattern.Text() + " " + operation.Count));
    }

    [Fact]
    public void AtMostAHundredOperationsTheCallsOfTheOthersAndOfUnknownMethodsLeftOut()
    {
        List<PatternedCall> calls = [Call("FETCH", "/x", PatternStatus.Confirmed, "/x", "", null, "200", null)];
        foreach (int index in Enumerable.Range(0, TrafficConsolidation.Operations + 1))
        {
            calls.Add(Call("GET", "/p" + index, PatternStatus.Confirmed, "/p" + index, "", null, "200", null));
            calls.Add(Call("GET", "/p" + index, PatternStatus.Confirmed, "/p" + index, "", null, "200", null));
        }

        var consolidated = consolidation.Consolidate(calls);

        Assert.Equal(TrafficConsolidation.Operations, consolidated.Report.Operations.Count);
        Assert.Equal("/p99", consolidated.Report.Operations[^1].Operation.Pattern.Text());
        Assert.Equal(3, consolidated.Report.Pending.LeftOut);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("POST")]
    [InlineData("DELETE")]
    [InlineData("OPTIONS")]
    [InlineData("HEAD")]
    [InlineData("PATCH")]
    [InlineData("TRACE")]
    public void EachMethodOpenApiNamesIsAnOperationOfTheDocument(string method)
    {
        var consolidated = consolidation.Consolidate([Call(method, "/orders", PatternStatus.Confirmed, "/orders", "", null, "200", null)]);

        Assert.Equal([method + " /orders"], consolidated.Report.Operations.Select(operation => operation.Operation.Key()));
        Assert.Equal(0, consolidated.Report.Pending.LeftOut);
    }

    [Fact]
    public void TheSameCallsGiveTheSameDocument()
    {
        PatternedCall[] calls = [PostCall("{\"b\":1,\"a\":{\"z\":true,\"y\":[1]}}", "{}"), Get("/orders/1", "x=1")];

        Assert.Equal(consolidation.Consolidate(calls).Document, consolidation.Consolidate(calls).Document);
    }

    private static string Name(int index) => string.Concat((char)('a' + (index / 26)), (char)('a' + (index % 26)));

    private static List<string> Fields(ConsolidatedDocument consolidated) =>
        [.. consolidated.Report.Operations.SelectMany(operation => operation.Fields).Select(Field).Where(field => !field.StartsWith("response", StringComparison.Ordinal))];

    private static string Field(InferredField field)
    {
        var presence = field.Observation.Presence;
        var shares = field.Observation.Shares;
        return field.At.Place + " " + field.At.Path + " " + presence.Present + "/" + presence.Of + " "
            + string.Join(", ", shares.Shares.Select(share => share.Kind.Type() + " " + share.Count))
            + (shares.Conflict() ? " conflict" : string.Empty);
    }

    private static PatternedCall PostCall(string body, string response) =>
        Call("POST", "/orders", PatternStatus.Confirmed, "/orders", "", new ObservedBody(body, Json), "201", new ObservedBody(response, Json));

    private static PatternedCall Get(string path, string query) =>
        Call("GET", "/orders/{orderId}", PatternStatus.Confirmed, path, query, null, "200", null);

    private static PatternedCall Call(
        string method, string pattern, PatternStatus status, string path, string query, ObservedBody? request, string responseStatus, ObservedBody? response) =>
        new(
            new DecidedPattern(Pattern(pattern), status),
            new ObservedCall(new ObservedRequest(new CallTarget(method, path), new ObservedInput(query, request)), new ObservedResponse(responseStatus, response)));

    private static PathPattern Pattern(string text) => PathPattern.Parse(text, Person);
}
