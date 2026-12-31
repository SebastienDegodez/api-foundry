using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GraphQl;

namespace Foundry.UnitTest.GraphQlTraffic;

/// <summary>What the text of an observed query asks, and the texts that are not read: untrusted, none ever fails nor costs much.</summary>
public sealed class GraphQlQueriesTest
{
    [Fact]
    public void A_query_gives_its_root_its_arguments_its_aliases_and_its_fragments()
    {
        var asked = Asked("query One($n: String) { # a comment\n mine: claim(number: $n) { number ...F } } fragment F on Claim { amount }", """{"n":"1"}""");

        Assert.Equal(
            new AskedGraphQl("Query", Fields(new SelectedField(
                new AnsweredField("mine", new CalledField("claim", [new AskedArgument("number", new ExampleValue("\"1\""))])),
                new AskedSelection([Plain("number")], [new AskedFragment("Claim", Fields(Plain("amount")))])))),
            asked);
    }

    [Fact]
    public void A_mutation_is_told_from_a_query() => Assert.Equal(new AskedGraphQl("Mutation", Fields(Plain("claim"))), Asked("mutation { claim }"));

    [Theory]
    [InlineData("")]
    [InlineData("{ claim { number }")]
    [InlineData("query($n: String { claim }")]
    [InlineData("{ claim } { claims }")]
    [InlineData("fragment F on Claim { number }")]
    [InlineData("{ ...F }")]
    [InlineData("subscription { claimDecided { number } }")]
    public void Any_other_text_is_not_read(string query) => Assert.Null(Asked(query));

    [Fact]
    public void A_text_that_nests_without_end_is_not_read() =>
        Assert.Null(Asked(string.Concat(Enumerable.Repeat("{ a", 20_000)) + new string('}', 20_000)));

    [Fact]
    public void A_text_is_read_up_to_its_bound()
    {
        Assert.NotNull(Asked("{ claim }".PadRight(GraphQlQueries.Longest)));
        Assert.Null(Asked("{ claim }".PadRight(GraphQlQueries.Longest + 1)));
    }

    [Theory]
    [InlineData(1_000, true)]
    [InlineData(1_001, false)]
    public void The_fields_of_a_query_are_bounded(int fields, bool read) => Assert.Equal(read, Asked("{ " + string.Join(' ', Enumerable.Repeat("a", fields)) + " }") is not null);

    [Fact]
    public void Fragments_that_unfold_without_end_are_not_read()
    {
        Assert.Null(Asked("{ ...A } fragment A on Query { ...B } fragment B on Query { ...A }"));
        Assert.Null(Asked("{ ...F0 } " + string.Join(' ', Enumerable.Range(0, 30).Select(level => $"fragment F{level} on Query {{ ...F{level + 1} ...F{level + 1} }}")) + " fragment F30 on Query { a }"));
    }

    [Theory]
    [InlineData("a(b: [{0}])", "$v ")]
    [InlineData("a(b: {{ {0} }})", "c: $v ")]
    [InlineData("a {0}", "@skip(if: $v) ")]
    public void A_variable_used_without_end_is_not_read(string field, string use) => Assert.Null(
        Asked("query($v: String) { " + string.Format(System.Globalization.CultureInfo.InvariantCulture, field, string.Concat(Enumerable.Repeat(use, 5_000))) + " }", "{\"v\":\"" + new string('x', 500_000) + "\"}"));

    [Theory]
    [InlineData("b: $v ")]
    [InlineData("@include ")]
    public void A_fragment_used_again_counts_again_even_for_what_it_leaves_out(string use)
    {
        var written = string.Concat(Enumerable.Repeat(use, 6_000));
        Assert.Null(Asked("query($v: String) { " + string.Concat(Enumerable.Repeat("...F ", 400)) + "} fragment F on Query { a" + (use[0] == '@' ? " " + written : "(" + written + ")") + " }"));
    }

    [Fact]
    public void A_text_the_query_writes_is_the_one_a_variable_would_give() =>
        Assert.Equal("\"é \\\" \"", Asked("{ a(b: \"é \\\" \") }")?.Selection.Fields[0].Field.Called.Arguments[0].Value.Json);

    private static AskedGraphQl? Asked(string query, string variables = "{}") => GraphQlQueries.Asked(new SentGraphQl(query, new SentValues(null, JsonMembers.Of(variables))));

    private static SelectedField Plain(string name) => new(new AnsweredField(name, new CalledField(name, [])), Fields());

    private static AskedSelection Fields(params SelectedField[] fields) => new([.. fields], []);
}
