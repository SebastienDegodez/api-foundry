using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.GraphQlTraffic;

/// <summary>What is read of an answer beyond the scenarios: values no one expects there, and what a query and an answer cost together.</summary>
public sealed class AnswerReaderTest
{
    [Theory]
    [InlineData("""{"number":{"photos":[1]}}""", """{"number":{"photos":[1]}}""")]
    [InlineData("""[[{"number":"1","x":2}],[]]""", """[[{"number":"1"}],[]]""")]
    [InlineData("12", "12")]
    public void A_value_of_another_form_than_the_schema_says_is_kept_whole(string answered, string kept)
    {
        var types = new AnswerTypes(new Dictionary<string, AnswerType> { ["Claim"] = new(["Claim"], new Dictionary<string, string> { ["number"] = "String" }) });

        Assert.Equal(kept, new AnswerReader(types).Read("Claim", Asked("{ number }"), new ExampleValue(answered))?.Value?.Json);
    }

    /// <summary>What a query asks that the schema does not have is refused even where the answer gives no value to see it on.</summary>
    [Theory]
    [InlineData("{ claim { number } }", 1)]
    [InlineData("{ claim { nope } }", 0)]
    [InlineData("{ claim { nope { x } } }", 0)]
    [InlineData("{ claim { status { x } } }", 0)]
    [InlineData("{ claim { policy } }", 0)]
    [InlineData("{ claim { policy { nope } } }", 0)]
    [InlineData("{ claim { ... on Nope { nope } } }", 1)]
    [InlineData("{ claim { ... on Claim { nope } } }", 0)]
    [InlineData("{ claim { ... { number __typename } } }", 1)]
    [InlineData("{ claim }", 0)]
    [InlineData("{ claim { owner { siret } } }", 0)]
    [InlineData("{ claim { owner { name ... on Company { siret } } } }", 1)]
    public async Task A_query_the_schema_does_not_allow_gives_no_example_whatever_is_answered(string query, int candidates)
    {
        var contract = Assert.IsType<GraphQlContract>(await new GeneratedContractReader(new OpenApiContractReader()).ExampleContractAsync(ClaimsGraph.Schema(), TestContext.Current.CancellationToken));

        Assert.Equal(candidates, contract.CasesFor([Observed(query, """{"data":{"claim":null}}""")]).Cases.Stream().Count());
    }

    [Theory]
    [InlineData("number", 500, 2_000, 1)]
    [InlineData("number", 500, 2_001, 0)]
    [InlineData("policy", 499, 1_000, 1)]
    [InlineData("policy", 499, 1_001, 0)]
    public async Task What_a_query_and_its_answer_cost_together_is_bounded(string asked, int fields, int objects, int candidates)
    {
        var contract = Assert.IsType<GraphQlContract>(await new GeneratedContractReader(new OpenApiContractReader()).ExampleContractAsync(ClaimsGraph.Schema(), TestContext.Current.CancellationToken));
        var numbers = string.Join(' ', Enumerable.Repeat("number", fields));
        var query = "{ claims { " + (asked == "policy" ? "policy { " + numbers + " }" : numbers) + " } }";
        var answer = string.Join(',', Enumerable.Repeat(asked == "policy" ? "{\"policy\":{\"number\":\"1\"}}" : "{\"number\":\"1\"}", objects));

        Assert.Equal(candidates, contract.CasesFor([Observed(query, "{\"data\":{\"claims\":[" + answer + "]}}")]).Cases.Stream().Count());
    }

    /// <summary>A fragment within another is walked again for each object: a chain of them costs its depth.</summary>
    [Fact]
    public async Task Fragments_within_one_another_count_for_their_depth()
    {
        var contract = Assert.IsType<GraphQlContract>(await new GeneratedContractReader(new OpenApiContractReader()).ExampleContractAsync(ClaimsGraph.Schema(), TestContext.Current.CancellationToken));
        var chain = string.Join(' ', Enumerable.Range(0, 400).Select(level => $"fragment F{level} on Claim {{ number ...F{level + 1} }}")) + " fragment F400 on Claim { number }";

        Assert.Empty(contract.CasesFor([Observed("{ claims { ...F0 } } " + chain, "{\"data\":{\"claims\":[" + string.Join(',', Enumerable.Repeat("{}", 1_000)) + "]}}")]).Cases.Stream());
    }

    private static ObservedGraphQl Observed(string query, string answered)
    {
        var json = new MediaType("application/json");
        var request = GraphQlRequest.Of(new ObservedCall(
            new ObservedRequest(new CallTarget("POST", "/graphql"), new ObservedInput(string.Empty, new ObservedBody("{\"query\":\"" + query + "\"}", json))),
            new ObservedResponse("200", new ObservedBody(answered, json)))).Read!;
        return new ObservedGraphQl(GraphQlQueries.Asked(request.Sent)!, request);
    }

    private static AskedSelection Asked(string selection) => GraphQlQueries.Asked(new SentGraphQl(selection, new SentValues(null, JsonMembers.None())))!.Selection;
}
