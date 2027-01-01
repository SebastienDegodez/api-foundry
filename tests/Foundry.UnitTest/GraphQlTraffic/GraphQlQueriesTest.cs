using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GraphQl;

namespace Foundry.UnitTest.GraphQlTraffic;

/// <summary>What the text of an observed query asks, and the texts that are not read: untrusted, none ever fails.</summary>
public sealed class GraphQlQueriesTest
{
    [Fact]
    public void A_query_gives_its_operation_its_arguments_and_its_fields_at_any_depth()
    {
        var asked = GraphQlQueries.Asked("query One($n: String, $s: S) { # a comment\n claim(number: $n, status: $s) { number policy { holder } } }");

        Assert.Equal(
            new AskedGraphQl(
                new AskedCall(OperationKey.OfGraphQl("claim", false), [new AskedArgument("number", "n"), new AskedArgument("status", "s")]),
                Fields(new AnswerField("number", Fields()), new AnswerField("policy", Fields(new AnswerField("holder", Fields()))))),
            asked);
    }

    [Fact]
    public void A_mutation_is_told_from_a_query() =>
        Assert.Equal(OperationKey.OfGraphQl("claim", true), GraphQlQueries.Asked("mutation { claim }")?.Call.Operation);

    [Theory]
    [InlineData("")]
    [InlineData("{ claim { number }")]
    [InlineData("query($n: String { claim }")]
    [InlineData("{ claim } { claims }")]
    [InlineData("{ claim } fragment F on Claim { number }")]
    [InlineData("fragment F on Claim { number }")]
    [InlineData("{ claim claims }")]
    [InlineData("{ ...F }")]
    [InlineData("subscription { claimDecided { number } }")]
    [InlineData("query($n: String = \"1\") { claim(number: $n) { number } }")]
    [InlineData("query($n: String) { claim(number: $n, status: OPEN) { number } }")]
    [InlineData("{ one: claim { number } }")]
    [InlineData("{ claim @skip(if: true) { number } }")]
    [InlineData("{ claim { code: number } }")]
    [InlineData("{ claim { number @include(if: true) } }")]
    [InlineData("query($n: String) { claim { policy(number: $n) { holder } } }")]
    [InlineData("{ claim { ... on Claim { number } } }")]
    [InlineData("{ claim { policy { ...F } } }")]
    [InlineData("{ claim { __typename number } }")]
    [InlineData("{ claim { policy { number } policy { holder } } }")]
    [InlineData("query($a: String, $b: String) { claim(number: $a, number: $b) { number } }")]
    public void Any_other_writing_is_not_read(string query) => Assert.Null(GraphQlQueries.Asked(query));

    [Fact]
    public void A_text_that_nests_without_end_is_not_read() =>
        Assert.Null(GraphQlQueries.Asked(string.Concat(Enumerable.Repeat("{ a", 100_000)) + new string('}', 100_000)));

    private static AskedFields Fields(params AnswerField[] fields) => new([.. fields]);
}
