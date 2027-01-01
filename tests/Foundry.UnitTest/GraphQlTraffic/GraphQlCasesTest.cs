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

    /// <summary>The fields count by their place in the answer: those of a fragment on one type of several, those of a field asked twice, not one asked with arguments.</summary>
    [Theory]
    [InlineData("{ claim { number amount } }", """{ claim { owner { __typename ... on Person { name birthYear } } } }""", """{"claim":{"owner":{"__typename":"Person","name":"A","birthYear":1980}}}""", true)]
    [InlineData("{ claim { number amount } }", "{ claim { status amount photo(size: 1) } }", """{"claim":{"status":"DECIDED","amount":1,"photo":"p"}}""", false)]
    public async Task The_call_that_asks_for_the_most_places_gives_the_example(string first, string second, string data, bool isSecond)
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content, (first, """{"claim":{"number":"1","amount":1}}"""), (second, data));

        Assert.Equal(isSecond, !Assert.Single(cases.Stream()).First.Response().Payload!.Body!.Json.Contains("number", StringComparison.Ordinal));
    }

    [Fact]
    public async Task What_two_fragments_ask_of_a_field_counts_together()
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content,
            ("""{ search { __typename ... on Claim { number } } }""", """{"search":[{"__typename":"Claim","number":"1"}]}"""),
            ("""{ search { __typename ... on Claim { policy { number } } ... on Claim { policy { holder } } } }""", """{"search":[{"__typename":"Claim","policy":{"number":"P","holder":"A"}}]}"""));

        Assert.Contains("holder", Assert.Single(cases.Stream()).First.Response().Payload!.Body!.Json, StringComparison.Ordinal);
    }

    /// <summary>The server leaves out the status one call asks: as empty as the first call of the other case, it differs from what the second one told of it.</summary>
    [Fact]
    public async Task Two_cases_whose_first_calls_gave_the_same_stay_apart()
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content,
            ("""{ claim(number: \"1\") { number policy { number holder } } }""", """{"claim":{"number":"1","policy":null}}"""),
            ("""{ claim(number: \"2\") { status owner { __typename name } } }""", """{"claim":{"status":"DECIDED","owner":null}}"""),
            ("""{ claim(number: \"3\") { number status } }""", """{"claim":{"number":"3"}}"""));

        Assert.Equal([2, 1], cases.Stream().Select(found => found.Calls().Value));
    }

    [Fact]
    public async Task What_a_case_knows_stays_known_after_a_call_that_did_not_ask_it()
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content,
            ("""{ claim(number: \"1\") { status amount policy { number holder } } }""", """{"claim":{"status":"DECIDED","amount":1,"policy":{"number":"P","holder":"A"}}}"""),
            ("""{ claim(number: \"2\") { number amount } }""", """{"claim":{"number":"2","amount":1}}"""),
            ("""{ claim(number: \"3\") { status } }""", """{"claim":{"status":"DECLARED"}}"""));

        Assert.Equal([2, 1], cases.Stream().Select(found => found.Calls().Value));
    }

    /// <summary>Asked with arguments too, under another name: the place is the one asked without any, at every depth.</summary>
    [Fact]
    public async Task A_field_asked_with_and_without_arguments_was_asked()
    {
        var cases = await CasesAsync("type Query { one: Wide } type Wide { text(size: Int): String within: Deep } type Deep { text(size: Int): String size: Int }",
            ("{ one { short: text(size: 1) text within { short: text(size: 1) text size } } }", """{"one":{"short":"a","text":"ab","within":{"short":"a","text":"ab","size":2}}}"""));

        Assert.Empty(NotAsked(Assert.Single(cases.Stream())));
    }

    [Fact]
    public async Task Two_codes_are_not_one_that_reads_as_both()
    {
        var cases = await CasesAsync(ClaimsGraph.Schema().Content,
        [
            Observed("""{ claim(number: \"1\") { number } }""", """{"errors":[{"message":"m","extensions":{"code":"A B"}}]}"""),
            Observed("""{ claim(number: \"2\") { number } }""", """{"errors":[{"message":"m","extensions":{"code":"A"}},{"message":"m","extensions":{"code":"B"}}]}"""),
        ]);

        Assert.Equal(2, cases.Stream().Count());
    }

    [Fact]
    public async Task At_most_twenty_errors_are_kept()
    {
        var errors = string.Join(',', Enumerable.Range(0, 21).Select(rank => $$"""{"message":"m{{rank}}"}"""));

        var answer = Body(Assert.Single((await CasesAsync(ClaimsGraph.Schema().Content, [Observed("{ claim { number } }", "{\"data\":null,\"errors\":[" + errors + "]}")])).Stream()));

        Assert.Equal((true, false), (answer.Contains("\"m19\"", StringComparison.Ordinal), answer.Contains("\"m20\"", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(101, false)]
    [InlineData(0, false)]
    public async Task A_text_too_long_or_empty_is_no_code(int length, bool kept)
    {
        var failed = Observed("{ claim { number } }", "{\"data\":null,\"errors\":[{\"message\":\"m\",\"extensions\":{\"code\":\"" + new string('a', length) + "\"}}]}");

        Assert.Equal(kept, Body(Assert.Single((await CasesAsync(ClaimsGraph.Schema().Content, [failed])).Stream())).Contains("extensions", StringComparison.Ordinal));
    }

    /// <summary>What the schema requires is owed by no one once the errors took its place; the arguments, and a value given beside the errors, still are judged.</summary>
    [Theory]
    [InlineData("{ openClaims }", """{"data":{"openClaims":null},"errors":[{"message":"m"}]}""", "")]
    [InlineData("{ openClaims }", """{"data":{"openClaims":null}}""", "response.body.data.openClaims OutsideContract")]
    [InlineData("{ claim { number } }", """{"data":12,"errors":[{"message":"m"}]}""", "")]
    [InlineData("{ claim(number: 12) { number } }", """{"data":null,"errors":[{"message":"m"}]}""", "request.body.variables.number OutsideContract")]
    [InlineData("{ claim { number status } }", """{"data":{"claim":{"number":"1","status":"LOST"}},"errors":[{"message":"m"}]}""", "response.body.data.claim.status OutsideContract")]
    public async Task What_the_errors_took_the_place_of_is_not_judged(string query, string answered, string notes)
    {
        var candidate = Assert.Single((await CasesAsync(ClaimsGraph.Schema().Content, [Observed(query, answered)])).Stream()).Candidate();

        Assert.Equal(notes, string.Join(", ", candidate.Values().Notes.Select(note => note.Path.Text + " " + note.Reason)));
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

    private static string Body(ObservedCase found) => found.Candidate().Response().Payload!.Body!.Json;

    private static IEnumerable<string> NotAsked(ObservedCase found) =>
        found.Candidate().Values().Notes.Where(note => note.Reason == "FieldsNotAsked").Select(note => note.Path.Text);

    private static async Task<ObservedCases> CasesAsync(string schema, params (string Query, string Data)[] calls) =>
        await CasesAsync(schema, calls.Select(call => Observed(call.Query, "{\"data\":" + call.Data + "}")));

    private static async Task<ObservedCases> CasesAsync(string schema, IEnumerable<ObservedGraphQl> calls)
    {
        var document = new ContractDocument("claims-graph.graphql", schema.Contains("microcksId", StringComparison.Ordinal) ? schema : "# microcksId: claims-graph : 1.0.0\n" + schema);
        var contract = Assert.IsType<GraphQlContract>(await new GeneratedContractReader(new OpenApiContractReader()).ExampleContractAsync(document, TestContext.Current.CancellationToken));
        return contract.CasesFor(calls).Cases;
    }

    private static ObservedGraphQl Observed(string query, string answered)
    {
        var json = new MediaType("application/json");
        var request = GraphQlRequest.Of(new ObservedCall(
            new ObservedRequest(new CallTarget("POST", "/graphql"), new ObservedInput(string.Empty, new ObservedBody("{\"query\":\"" + query + "\"}", json))),
            new ObservedResponse("200", new ObservedBody(answered, json)))).Read!;
        return new ObservedGraphQl(GraphQlQueries.Asked(request.Sent)!, request);
    }
}
