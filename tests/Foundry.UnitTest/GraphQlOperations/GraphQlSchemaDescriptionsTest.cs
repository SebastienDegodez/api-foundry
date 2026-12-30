using System.Diagnostics;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.GraphQlOperations;

/// <summary>What the reader keeps of a GraphQL schema, and the texts it refuses, each quickly.</summary>
public sealed class GraphQlSchemaDescriptionsTest
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Fact]
    public void The_extensions_of_a_type_are_merged_into_it()
    {
        var types = Read("""
            type Query { film: Int } extend type Query { film: String other: Int }
            interface I { a: Int } extend interface I { b: Int }
            union U = Query extend union U = Mutation
            "Un choix" enum E { "Le premier" ONE } extend enum E { TWO @deprecated }
            input P { a: Int } extend input P @oneOf { b: Int = 1 }
            type Mutation { a: Int } extend type Mutation implements I
            directive @own on FIELD
            """).Types.ToDictionary(type => type.Name);

        Assert.Equal(["film: Int", "other: Int"], types["Query"].Fields.Select(field => field.Name + ": " + field.Type));
        Assert.Equal(["a", "b"], types["I"].Fields.Select(field => field.Name));
        Assert.Equal([new DescribedGraphQlName("Mutation", null)], types["I"].Names);
        Assert.Equal([new DescribedGraphQlName("Query", null), new("Mutation", null)], types["U"].Names);
        Assert.Equal([new DescribedGraphQlName("ONE", null) { Description = "Le premier" }, new("TWO", "")], types["E"].Names);
        Assert.Equal(("Un choix", DescribedGraphQlKind.Enumeration), (types["E"].Description, types["E"].Kind));
        Assert.Equal(DescribedGraphQlKind.OneOfInput, types["P"].Kind);
    }

    [Theory]
    [InlineData("type Query { a: Int } type Mutation { a: Int } type Subscription { a: Int }", "Query Query, Mutation Mutation, Subscription Subscription")]
    [InlineData("type Mutation { a: Int }", "Mutation Mutation")]
    [InlineData("schema { mutation: M query: Root } type Root { a: Int } type M { a: Int } type Subscription { a: Int }", "Query Root, Mutation M")]
    [InlineData("type Query { a: Int } type S { a: Int } extend schema { subscription: S }", "Query Query, Subscription S")]
    [InlineData("type Query { a: Int } extend schema @own", "Query Query")]
    [InlineData("type Film { a: Int }", "")]
    public void The_types_a_call_starts_from_are_those_the_schema_names(string schema, string roots) =>
        Assert.Equal(roots, string.Join(", ", Read(schema).Roots.Select(root => root.Verb + " " + root.Type)));

    [Fact]
    public void A_default_value_is_kept_as_GraphQL_writes_it()
    {
        var field = Read("""
            type Query { film(a: Int = 10 b: Float = 1.5 c: Boolean = true d: E = ONE e: [Int] = [1, 2] f: P = {x: "é'\"", y: null} g: String = "une\nligne" h: String): [[Int!]]! }
            """).Types[0].Fields[0];

        Assert.Equal("[[Int!]]!", field.Type);
        Assert.Equal(["10", "1.5", "true", "ONE", "[1, 2]", "{x: \"é'\\\"\", y: null}", "\"une\\nligne\"", null], field.Arguments.Select(argument => argument.Default));
    }

    [Fact]
    public void A_description_without_a_word_is_none()
    {
        var type = Read("\"\"\"\n  Un film  \n\"\"\" type Query { \"  \" film(\"clé\" a: Int @deprecated(reason: \"b\")): Int }").Types[0];

        Assert.Equal(("Un film", null), (type.Description, type.Fields[0].Description));
        Assert.Equal(("clé", "b"), (type.Fields[0].Arguments[0].Description, type.Fields[0].Arguments[0].Deprecation));
    }

    [Theory]
    [InlineData("")]
    [InlineData("openapi: 3.1.0")]
    [InlineData("{\"openapi\": \"3.1.0\"}")]
    [InlineData("query { film }")]
    [InlineData("type Query { film(id: String: Film }")]
    [InlineData("type Query { film(a: String = \"sans fin): Int }")]
    public void A_text_that_is_no_schema_is_refused(string text) => Assert.Throws<ContractNotReadableException>(() => Read(text));

    [Fact]
    public void A_text_too_long_or_a_name_too_long_is_refused_as_too_large()
    {
        Assert.Equal(ContractNotReadableReason.TooLarge, Refusal("type Query { a: Int } #" + new string('x', 3 * 1024 * 1024)).Reason);
        Assert.Equal(ContractNotReadableReason.TooLarge, Refusal("type Query { " + new string('x', 501) + ": Int }").Reason);
        Assert.Equal(500, Read("type Query { " + new string('x', 500) + ": Int }").Types[0].Fields[0].Name.Length);
    }

    [Theory]
    [InlineData("type Query { a: ", "[", "Int", "]", " }")]
    [InlineData("type Query { a(b: Int = ", "[", "1", "]", "): Int }")]
    [InlineData("type Query { a(b: Int = ", "{a:", "1", "}", "): Int }")]
    public void A_text_nested_without_end_is_refused_at_once(string before, string open, string inner, string close, string after)
    {
        var watch = Stopwatch.StartNew();
        const int Levels = 300_000;

        Assert.Throws<ContractNotReadableException>(() => Read(before + string.Concat(Enumerable.Repeat(open, Levels)) + inner + string.Concat(Enumerable.Repeat(close, Levels)) + after));
        Assert.True(watch.Elapsed < Patience);
    }

    /// <summary>Forty types, each of which gives the next one a hundred times, or takes it.</summary>
    [Theory]
    [InlineData("type", "film: T0")]
    [InlineData("input", "film(a: T0!): Int")]
    public void Types_that_multiply_at_each_level_end_within_the_bounds_of_a_page(string kind, string film)
    {
        var watch = Stopwatch.StartNew();
        var required = kind == "input" ? "!" : string.Empty;
        var page = Sdl.Page($"type Query {{ {film} }}\n" + Sdl.Many(40, level => $"{kind} T{level} {{ v: Int " + Sdl.Many(100, rank => $"f{rank}: T{level + 1}{required}") + " }") + $"\n{kind} T40 {{ v: Int }}");

        Assert.True(watch.Elapsed < Patience);
        Assert.True((page.Detail!.Types.Choices.Count + page.Detail.Inputs.Choices.Count) is > 0 and <= 20);
        Assert.Equal(kind == "input", page.Detail.Call is null);
    }

    private static ContractGraphQl Read(string schema) => new GraphQlSchemaDescriptions().Schema(schema);

    private static ContractNotReadableException Refusal(string schema) => Assert.Throws<ContractNotReadableException>(() => Read(schema));
}
