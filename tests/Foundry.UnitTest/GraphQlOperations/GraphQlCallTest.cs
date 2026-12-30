using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.GraphQlOperations;

/// <summary>The call to copy: what it asks, the example of its variables, and what it never asks.</summary>
public sealed class GraphQlCallTest
{
    [Theory]
    [InlineData("type Query { film: Int }", "query film {\n  film\n}")]
    [InlineData("scalar Date type Query { film: [Date!] }", "query film {\n  film\n}")]
    [InlineData("type Query { film: A } type A { a: A }", "query film {\n  film {\n    __typename\n  }\n}")]
    [InlineData("type Query { film: A } type A { a: Int, old: Int @deprecated, one(id: ID!): Int, two(id: ID! = 1): Int }", "query film {\n  film {\n    a\n    two\n  }\n}")]
    [InlineData("type Query { film: A } type A { a: Int, u: U, m: Missing } union U = B type B { b: Int }", "query film {\n  film {\n    a\n    u {\n      __typename\n    }\n  }\n}")]
    [InlineData("type Query { film: A } type A { i: I } interface I { x: Int }", "query film {\n  film {\n    i {\n      x\n    }\n  }\n}")]
    [InlineData("type Query { film: A } type A { x: Int, b: B } type B { c: C } type C { d: D } type D { y: Int }", "query film {\n  film {\n    x\n  }\n}")]
    [InlineData("type Query { film: A } type A { b: B } type B { c: C } type C { z: Int }", "query film {\n  film {\n    b {\n      c {\n        z\n      }\n    }\n  }\n}")]
    [InlineData("type Query { film: Missing }", "query film {\n  film\n}")]
    public void A_call_asks_for_what_the_schema_lets_it_ask(string schema, string query) => Assert.Equal(query, Query(schema));

    [Fact]
    public void An_interface_is_asked_for_its_own_fields_then_for_those_of_each_type()
    {
        const string Schema = "type Query { film: I } interface I { x: Int } type A implements I { x: Int, a: Int, b: B } type B implements I { x: Int, a: Int, b: Int }";

        Assert.Equal(
            "query film {\n  film {\n    __typename\n    x\n    ...AFields\n    ...BFields\n  }\n}\n\nfragment AFields on A {\n  a\n}\n\nfragment BFields on B {\n  a\n  b\n}",
            Query(Schema));
    }

    [Fact]
    public void Two_types_never_answer_the_same_name_with_another_type()
    {
        var query = Query("type Query { film: U } union U = A | B type A { x: Int, a: Int } type B { x: String, b: Int }");

        Assert.EndsWith("fragment AFields on A {\n  x\n  a\n}\n\nfragment BFields on B {\n  b\n}", query, StringComparison.Ordinal);
    }

    [Fact]
    public void A_call_asks_ten_types_of_a_union_at_most()
    {
        var query = Query("type Query { film: U } union U = " + string.Join(" | ", Enumerable.Range(0, 12).Select(rank => $"T{rank}")) + "\n" + Sdl.Many(12, rank => $"type T{rank} {{ x{rank}: Int }}"));

        Assert.Equal(10, query.Split("...").Length - 1);
        Assert.Contains("...T9Fields", query, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(77, true)]
    [InlineData(78, false)]
    public void Beyond_eighty_lines_a_call_asks_a_level_less(int fields, bool nested)
    {
        var query = Query("type Query { film: A } type A { z: Int, b: B } type B { " + Sdl.Many(fields, rank => $"x{rank}: Int") + " }");

        Assert.Equal(nested, query.Contains("b {", StringComparison.Ordinal));
        Assert.Contains("    z", query, StringComparison.Ordinal);
    }

    [Fact]
    public void A_call_considers_the_first_two_hundred_fields_of_a_type()
    {
        var query = Query("type Query { film: A } type A { " + Sdl.Many(205, rank => $"x{rank}: Int") + " }");

        Assert.Contains("x199\n", query, StringComparison.Ordinal);
        Assert.DoesNotContain("x200", query, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a: Int, b: Float, c: Boolean, d: ID, e: String, f: Date, g: Missing", """{"a":1,"b":1.5,"c":true,"d":"id","e":"string","f":"string","g":"string"}""")]
    [InlineData("a: E, b: Old, c: [E!]!", """{"a":"TWO","b":"ONLY","c":["TWO"]}""")]
    [InlineData("a: Int = 5, b: E = ONE, c: Boolean = false, d: String = null, e: _E = _x", """{"a":5,"b":"ONE","c":false,"d":null,"e":"_x"}""")]
    [InlineData("a: [Int] = [1, 2], b: P = {x: 3}", """{"a":[1],"b":{"x":1}}""")]
    [InlineData("a: Loop, b: Many", """{"a":{"x":1,"must":null},"b":{"must":[]}}""")]
    [InlineData("a: Choice, b: Deep", """{"a":{"x":1},"b":{"p":{"x":1}}}""")]
    [InlineData("a: Boolean = true", """{"a":true}""")]
    [InlineData("a: Part", """{"a":{"p":{"x":1}}}""")]
    [InlineData("a: String = \"dit \\\"oui\\\"\\n\"", """{"a":"dit \"oui\"\n"}""")]
    public void An_example_gives_each_variable_a_value_of_its_type(string arguments, string variables)
    {
        var call = Call("type Query { film(" + arguments + """
            ): Int }
            scalar Date
            enum E { ONE @deprecated TWO }
            enum _E { _x }
            enum Old { ONLY @deprecated }
            input P { x: Int! }
            input Loop { x: Int, must: Loop!, may: Loop }
            input Many { must: [Many!]!, may: P }
            input Choice @oneOf { x: Int, y: Int }
            input Deep @oneOf { p: P }
            input Part { p: P!, q: P, r: P! = {x: 2} }
            """);

        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(variables).RootElement, JsonDocument.Parse(call!.Variables).RootElement), call.Variables);
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void A_default_value_too_long_makes_no_example(int length, bool kept)
    {
        var call = Call("type Query { film(a: String = \"" + new string('x', length - 2) + "\"): Int }");

        Assert.Equal(!kept, call!.Variables.Contains("\"string\"", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public void An_example_holds_five_hundred_values_at_most(int arguments, bool given) =>
        Assert.Equal(given, Call("type Query { film(" + Sdl.Many(arguments, rank => $"a{rank}: Int") + "): Int }") is not null);

    [Theory]
    [InlineData(499, true)]
    [InlineData(500, false)]
    public void The_fields_of_an_input_type_count_among_these_values(int fields, bool given) =>
        Assert.Equal(given, Call("type Query { film(a: A): Int } input A { " + Sdl.Many(fields, rank => $"a{rank}: Int") + " }") is not null);

    [Fact]
    public void Without_the_address_of_Microcks_the_command_is_left_out()
    {
        var page = Foundry.Application.Catalogue.GraphQlOperationViewModel.Of(ApiIdentity.Of("films-graph", "1.0.0"), "QUERY film", Sdl.Kept("type Query { film: Int }"), null);

        Assert.Null(page.Detail!.Call!.Curl);
        Assert.Equal("{}", page.Detail.Call.Variables);
    }

    [Theory]
    [InlineData("films graph", "1.0.0", "https://mocks.acme.test/graphql/films+graph/1.0.0")]
    [InlineData("films-graph", "1.0.0", "https://mocks.acme.test/graphql/films-graph/1.0.0")]
    public void The_mock_of_a_GraphQL_API_has_its_own_address(string name, string version, string address) =>
        Assert.Equal(address, MockAddress.OfGraphQl(new Uri("https://mocks.acme.test"), ApiIdentity.Of(name, version)).Value);

    private static string Query(string schema) => Call(schema)!.Query;

    private static Foundry.Application.Catalogue.GraphQlCallViewModel? Call(string schema) => Sdl.Detail(schema).Call;
}
