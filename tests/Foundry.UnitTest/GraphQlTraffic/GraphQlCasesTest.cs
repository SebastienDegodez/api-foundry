using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.GraphQlTraffic;

/// <summary>What the cases of a GraphQL API keep of their calls beyond the scenarios: how many, how much is said, and what the call kept late gives.</summary>
public sealed class GraphQlCasesTest
{
    [Fact]
    public async Task A_contract_keeps_at_most_a_hundred_cases_and_counts_the_calls_of_the_others()
    {
        var values = string.Join(' ', Enumerable.Range(0, 101).Select(rank => "V" + rank));
        var calls = Enumerable.Range(0, 101).Append(99).Select((rank, call) => ($$"""{ one(id: \"{{call}}\") }""", $$"""{"one":"V{{rank}}"}"""));

        var cases = await CasesAsync("type Query { one(id: String): Kind } enum Kind { " + values + " }", [.. calls]);

        Assert.Equal((100, 1L, 0L), (cases.Stream().Count(), cases.LeftOutCalls(), cases.CallsOfSameArguments()));
        Assert.Equal(2, cases.Stream().Last().Calls().Value);
    }

    [Fact]
    public async Task At_most_two_hundred_fields_are_said_not_asked()
    {
        var fields = string.Join(' ', Enumerable.Range(0, 202).Select(rank => "f" + rank + ": Int"));

        var cases = await CasesAsync("type Query { one: Wide } type Wide { " + fields + " }", ("{ one { f0 } }", """{"one":{"f0":1}}"""));

        Assert.Equal(Enumerable.Range(1, 200).Select(rank => "response.body.data.one.f" + rank), NotAsked(Assert.Single(cases.Stream())));
    }

    [Theory]
    [InlineData("{ claims { number policy { number } } }", """{"claims":[{"number":"1","policy":{"number":"P"}},{"number":"2","policy":null}]}""", "status, amount, policy.holder, photo, owner")]
    [InlineData("{ claims { number photo(size: 1) status amount policy { number holder } owner { __typename } } }", """{"claims":[{"number":"1","photo":"p","status":"DECIDED","amount":1,"policy":null,"owner":{"__typename":"Person"}}]}""", "")]
    [InlineData("""{ search(text: \"a\") { __typename ... on Person { name } } }""", """{"search":[{"__typename":"Person","name":"A"}]}""", "")]
    public async Task A_field_not_asked_is_said_once_for_a_list_and_never_within_a_union(string query, string data, string fields)
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content, (query, data));

        Assert.Equal(fields, string.Join(", ", NotAsked(Assert.Single(cases.Stream())).Select(path => path["response.body.data.claims.".Length..])));
    }

    /// <summary>What is asked within a scalar, or within a field the schema does not have, is only seen in a value, which these answers do not give.</summary>
    [Theory]
    [InlineData("{ claim { status { x } } }", """{"claim":null}""")]
    [InlineData("{ claim { number { x } } }", """{"claim":{}}""")]
    [InlineData("{ claim { nope { x } } }", """{"claim":null}""")]
    public async Task A_query_no_server_accepts_stops_no_other(string query, string data)
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content, (query, data), ("{ openClaims }", """{"openClaims":3}"""));

        Assert.Contains(cases.Stream(), found => found.First.Operation().Value == "QUERY openClaims");
    }

    /// <summary>The case opens on arguments another example has: the call that gives its example asked for other fields, and changes what those before it said.</summary>
    [Fact]
    public async Task A_case_kept_on_a_later_call_gives_what_that_call_was_answered()
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content,
            ("""{ claim(number: \"1\") { status number photo amount } }""", """{"claim":{"status":"DECLARED","number":"1","photo":"a","amount":1}}"""),
            ("""{ claim(number: \"1\") { status number photo } }""", """{"claim":{"status":"DECIDED","number":"8f14e45f-ceea-467f-a0e6-1f3a5b7c9d10","photo":"a"}}"""),
            ("""{ claim(number: \"2\") { status number amount } }""", """{"claim":{"status":"DECIDED","number":"45c48cce-2e2d-4fbb-9a2c-7d1e0f3b5a21","amount":7}}"""));

        var kept = cases.Stream().Last();
        var candidate = kept.Candidate();

        Assert.Equal(2, kept.Calls().Value);
        Assert.Equal("""{"data":{"claim":{"status":"DECIDED","number":"{{ uuid() }}","amount":7}}}""", candidate.Response().Payload!.Body!.Json);
        Assert.Equal(["amount", "number", "status"], candidate.Values().Values.Select(trace => trace.Path.Text).Where(path => path.StartsWith("response", StringComparison.Ordinal))
            .Select(path => path.Split('.')[^1]).Order(StringComparer.Ordinal));
        Assert.Equal(["policy", "photo", "owner"], NotAsked(kept).Select(path => path.Split('.')[^1]));
    }

    private static IEnumerable<string> NotAsked(ObservedCase found) =>
        found.Candidate().Values().Notes.Where(note => note.Reason == "FieldsNotAsked").Select(note => note.Path.Text);

    private static async Task<ObservedCases> CasesAsync(string schema, params (string Query, string Data)[] calls)
    {
        var document = new ContractDocument("claims-graph.graphql", schema.Contains("microcksId", StringComparison.Ordinal) ? schema : "# microcksId: claims-graph : 1.0.0\n" + schema);
        var contract = Assert.IsType<GraphQlContract>(await new GeneratedContractReader(new OpenApiContractReader()).ExampleContractAsync(document, TestContext.Current.CancellationToken));
        return contract.CasesFor(calls.Select(call => Observed(call.Query, "{\"data\":" + call.Data + "}")));
    }

    private static ObservedGraphQl Observed(string query, string answered)
    {
        var json = new MediaType("application/json");
        var request = GraphQlRequest.Of(new ObservedCall(
            new ObservedRequest(new CallTarget("POST", "/graphql"), new ObservedInput(string.Empty, new ObservedBody("{\"query\":\"" + query + "\"}", json))),
            new ObservedResponse("200", new ObservedBody(answered, json))))!;
        return new ObservedGraphQl(GraphQlQueries.Asked(request.Sent)!, request);
    }
}
