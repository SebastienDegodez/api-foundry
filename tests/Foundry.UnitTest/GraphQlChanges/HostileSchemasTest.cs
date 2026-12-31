using System.Diagnostics;
using System.Globalization;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.ContractCompatibility;
using Microsoft.Extensions.Configuration;

namespace Foundry.UnitTest.GraphQlChanges;

/// <summary>A schema whose types hold one another is compared in time proportional to its text; one beyond the bounds is refused, never half compared.</summary>
public sealed class HostileSchemasTest
{
    /// <summary>Far above what a comparison takes, far below what an unbounded one would.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Fact]
    public void Types_that_each_hold_the_next_one_twice_are_read_once()
    {
        static string Doubling(string last) => "type Query { a: T0 }\n" + string.Concat(Enumerable.Range(0, 2000).Select(level =>
            string.Create(CultureInfo.InvariantCulture, $"type T{level} {{ l: T{level + 1} r: [T{level + 1}!]! back: T{level / 2} }}\n"))) + $"type T2000 {{ {last} }}\n";

        var compared = Compared(Doubling("a: Int b: Int"), Doubling("a: Int"));

        Assert.Equal("TYPE T2000", Assert.Single(compared.Changes).Operation);
        Assert.Equal(["QUERY a"], Assert.Single(compared.Reached).Operations);
    }

    [Fact]
    public void A_schema_of_many_operations_and_types_is_compared()
    {
        static string Large(string field) => "type Query {" + string.Concat(Enumerable.Range(0, 1000).Select(one => string.Create(CultureInfo.InvariantCulture, $" q{one}: T{one}")))
            + " }\n" + string.Concat(Enumerable.Range(0, 1000).Select(one => string.Create(CultureInfo.InvariantCulture, $"type T{one} {{ a: Int {field} next: T{(one + 1) % 1000} }}\n")));

        var compared = Compared(Large("b: Int"), Large(string.Empty));

        Assert.Equal((1000, "breaking"), (compared.Changes.Count, compared.Compatibility));
        Assert.All(compared.Reached, type => Assert.Equal(1000, type.Operations.Count));
    }

    [Fact]
    public void A_schema_woven_beyond_what_is_followed_is_not_compared()
    {
        const int Types = 260;
        static string Woven(string field) => "type Query { a: T0 }\n" + string.Concat(Enumerable.Range(0, Types).Select(one =>
            string.Create(CultureInfo.InvariantCulture, $"type T{one} {{ {field}") + string.Concat(Enumerable.Range(0, Types).Select(other => string.Create(CultureInfo.InvariantCulture, $" f{other}: T{other}"))) + " }\n"));

        Assert.Equal("unavailable", Compared(Woven("b: Int"), Woven(string.Empty)).Compatibility);
    }

    [Fact]
    public void A_schema_that_would_hold_too_many_facts_is_refused()
    {
        var shapes = new GraphQlContractShapes(10);

        Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => shapes.Shape("type Query {" + string.Concat(Enumerable.Range(0, 5000).Select(one => string.Create(CultureInfo.InvariantCulture, $" a{one}: Int"))) + " }")).Reason);
    }

    [Fact]
    public void The_readers_of_the_host_hold_a_schema_to_the_max_facts_setting()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection([new("foundry:compatibility:max-facts", "1")]).Build();

        Assert.Equal(ContractNotReadableReason.TooLarge,
            Assert.Throws<ContractNotReadableException>(() => ContractShapesByKind.From(configuration).Shape("type Query { a: Int b: Int }")).Reason);
    }

    [Fact]
    public void A_schema_too_large_to_be_read_is_known_by_its_heading_and_its_text()
    {
        var text = "# microcksId: films-graph : 1.0.0\ntype Query { a: Int }\n#" + new string('x', 3 * 1024 * 1024);

        var identified = new ContractIdentities(ProposedGraphQlPass.Shapes()).Identify(text)!;

        Assert.Equal(("films-graph", "1.0.0", true, ShapePrint.OfText(text).Digest), (identified.Name, identified.Version, identified.OfGraphQl, identified.Print));
        Assert.Null(new ContractIdentities(ProposedGraphQlPass.Shapes()).Identify(text.Replace("microcksId", "id", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("type Query { a: Query }")]
    [InlineData("type Query { a: A } type A implements A { a: A }")]
    [InlineData("type Query { a: A } interface A implements B { a: B } interface B implements A { a: A }")]
    [InlineData("type Query { a: U } union U = U")]
    [InlineData("type Query { a(x: I): Int } input I { i: I j: [I!]! }")]
    [InlineData("schema { query: Nowhere }")]
    [InlineData("schema { query: Q mutation: Q } type Q { a: Q }")]
    [InlineData("type Query { a: Int a: Int } type T { b: Int }")]
    [InlineData("type Query { a: T } type T { b: Int } type T { b: Int }")]
    [InlineData("enum Query { A }")]
    public void Types_that_hold_themselves_or_are_declared_wrongly_never_break_the_reading(string schema)
    {
        var refusal = Record.Exception(() => new GraphQlContractShapes().Shape(schema));

        Assert.True(refusal is null or ContractNotReadableException, refusal?.ToString());
        Assert.Empty(Compared(schema, schema).Changes);
    }

    private static ContractCompatibilityViewModel Compared(string current, string proposed)
    {
        var watch = Stopwatch.StartNew();
        var compared = ContractCompatibilityViews.Classify(ProposedGraphQlPass.Shapes(), current, proposed);
        Assert.True(watch.Elapsed < Patience, $"The comparison took {watch.Elapsed}.");
        return compared;
    }
}
