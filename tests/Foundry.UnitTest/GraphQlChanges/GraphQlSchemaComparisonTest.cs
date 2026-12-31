using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.GraphQlChanges;

/// <summary>
/// What <c>diff.classifier v1</c> says of two GraphQL schemas beyond the scenarios of the story: the verdict of each change by whether the
/// client sends or reads the value, one change told once, and what changes nothing.
/// </summary>
public sealed class GraphQlSchemaComparisonTest
{
    private const string Film = " type Film { id: ID! }";

    [Theory]
    // Operations.
    [InlineData("a: Int b: Int", "a: Int", "QUERY b ·  · operation removed · breaking")]
    [InlineData("a: Int", "a: Int b: Int", "QUERY b ·  · operation added · compatible")]
    [InlineData("a: Int", "a: Int @deprecated", "QUERY a ·  · deprecated added · compatible")]
    [InlineData("a: Int @deprecated", "a: Int", "QUERY a ·  · deprecated removed · compatible")]
    // What the client reads: a promise added breaks nobody, one removed does.
    [InlineData("a: Int", "a: Int!", "QUERY a · output · non-null added · compatible")]
    [InlineData("a: Int!", "a: Int", "QUERY a · output · non-null removed · breaking")]
    [InlineData("a: [Int]", "a: [Int!]", "QUERY a · output [] · non-null added · compatible")]
    [InlineData("a: [[Int!]]", "a: [[Int]]", "QUERY a · output [] [] · non-null removed · breaking")]
    [InlineData("a: Int", "a: String", "QUERY a · output · type Int removed · breaking|QUERY a · output · type String added · risky")]
    [InlineData("a: Int!", "a: [Int!]!", "QUERY a · output · type Int removed · breaking|QUERY a · output · type [Int] added · risky")]
    // What the client sends: the reverse.
    [InlineData("a(x: Int): Int", "a: Int", "QUERY a · input () x · parameter removed · breaking")]
    [InlineData("a: Int", "a(x: Int): Int", "QUERY a · input () x · parameter added · compatible")]
    [InlineData("a: Int", "a(x: Int!): Int", "QUERY a · input () x · parameter added · breaking")]
    [InlineData("a: Int", "a(x: Int! = 1): Int", "QUERY a · input () x · parameter added · compatible")]
    [InlineData("a(x: Int): Int", "a(x: Int!): Int", "QUERY a · input () x · required added · breaking")]
    [InlineData("a(x: Int!): Int", "a(x: Int): Int", "QUERY a · input () x · required removed · compatible")]
    [InlineData("a(x: Int!): Int", "a(x: Int! = 1): Int", "QUERY a · input () x · default 1 added · compatible|QUERY a · input () x · required removed · compatible")]
    [InlineData("a(x: Int! = 1): Int", "a(x: Int!): Int", "QUERY a · input () x · default 1 removed · risky|QUERY a · input () x · required added · breaking")]
    [InlineData("a(x: Int = 1): Int", "a(x: Int! = 1): Int", "QUERY a · input () x · non-null added · breaking")]
    [InlineData("a(x: Int! = 1): Int", "a(x: Int = 1): Int", "QUERY a · input () x · non-null removed · compatible")]
    [InlineData("a(x: Int = 1): Int", "a(x: Int = 2): Int", "QUERY a · input () x · default 1 removed · risky|QUERY a · input () x · default 2 added · compatible")]
    [InlineData("a(x: [Int]): Int", "a(x: [Int!]): Int", "QUERY a · input () x [] · non-null added · breaking")]
    [InlineData("a(x: [Int]): Int", "a(x: [Int!]!): Int", "QUERY a · input () x · required added · breaking|QUERY a · input () x [] · non-null added · breaking")]
    // An Int is taken where a Float is expected, but as a variable declared Int; never the reverse, nor what the client reads.
    [InlineData("a(x: Int): Int", "a(x: Float): Int", "QUERY a · input () x · type Int removed · risky|QUERY a · input () x · type Float added · compatible")]
    [InlineData("a(x: [Int!]): Int", "a(x: [Float!]): Int", "QUERY a · input () x · type [Int] removed · risky|QUERY a · input () x · type [Float] added · compatible")]
    [InlineData("a(x: Int): Int", "a(x: [Float]): Int", "QUERY a · input () x · type Int removed · breaking|QUERY a · input () x · type [Float] added · compatible")]
    [InlineData("a(x: Float): Int", "a(x: Int): Int", "QUERY a · input () x · type Float removed · breaking|QUERY a · input () x · type Int added · compatible")]
    [InlineData("a: Int", "a: Float", "QUERY a · output · type Int removed · breaking|QUERY a · output · type Float added · risky")]
    [InlineData("a(x: Int): Int", "a(x: Int @deprecated): Int", "QUERY a · input () x · deprecated added · compatible")]
    [InlineData("a(x: Int): Int", "a(x: String): Int", "QUERY a · input () x · type Int removed · breaking|QUERY a · input () x · type String added · compatible")]
    public void An_operation_is_compared_by_what_it_asks_and_what_it_gives(string before, string after, string expected) =>
        Assert.Equal(expected.Split('|').Order(StringComparer.Ordinal), Changes(Query(before), Query(after)));

    [Theory]
    [InlineData("type T { a: Int b: Int }", "type T { a: Int }", "TYPE T · output b · property removed · breaking")]
    [InlineData("type T { a: Int }", "type T { a: Int b: Int! }", "TYPE T · output b · property added · compatible")]
    [InlineData("type T { a: Int }", "type T { a(x: Int!): Int }", "TYPE T · output a () x · parameter added · breaking")]
    [InlineData("type T { a(x: Int): Int }", "type T { a(x: Int!): Int }", "TYPE T · output a () x · required added · breaking")]
    [InlineData("type T { a(x: Int! = 1): Int }", "type T { a(x: Int = 1): Int }", "TYPE T · output a () x · non-null removed · compatible")]
    [InlineData("type T { a(x: [Int]): Int }", "type T { a(x: [Int!]): String }", "TYPE T · output a · type Int removed · breaking|TYPE T · output a · type String added · risky|TYPE T · output a () x [] · non-null added · breaking")]
    [InlineData("type T { a(x: Int = 1): Int }", "type T { a(x: Int! = 1): String! }", "TYPE T · output a · type Int removed · breaking|TYPE T · output a · type String added · risky|TYPE T · output a () x · non-null added · breaking")]
    [InlineData("type T { a: Int }", "type T { a: [String!]! }", "TYPE T · output a · type Int removed · breaking|TYPE T · output a · type [String] added · risky")]
    [InlineData("type T { a: Int }", "type T { a: Int @deprecated(reason: \"b\") }", "TYPE T · output a · deprecated added · compatible")]
    [InlineData("enum T { A B }", "enum T { A }", "TYPE T · output B · enum-value B removed · breaking")]
    [InlineData("enum T { A }", "enum T { A B @deprecated }", "TYPE T · output B · enum-value B added · risky")]
    [InlineData("enum T { A }", "enum T { A @deprecated }", "TYPE T · output A · deprecated A added · compatible")]
    [InlineData("scalar T", "enum T { A }", "TYPE T · output · nature enum added · risky|TYPE T · output · nature scalar removed · breaking|TYPE T · output A · enum-value A added · risky")]
    [InlineData("type T { a: Int } interface I { a: Int }", "type T implements I { a: Int } interface I { a: Int }", "TYPE T · output · implements I added · compatible")]
    [InlineData("type T implements I { a: Int } interface I { a: Int }", "type T { a: Int } interface I { a: Int }", "TYPE T · output · implements I removed · breaking")]
    [InlineData("interface T implements I { a: Int } interface I { a: Int }", "interface T { a: Int } interface I { a: Int }", "TYPE T · output · implements I removed · breaking")]
    [InlineData("interface T { a: Int } interface I { a: Int }", "interface T { a: Int } interface I { a: Int } extend interface T implements I", "TYPE T · output · implements I added · compatible")]
    [InlineData("type T { a: Int b: Int } type I { a: Int }", "type T implements I & Nowhere { a: Int } type I { a: Int }", "TYPE T · output b · property removed · breaking")]
    public void What_the_client_reads_is_compared_as_an_answer(string before, string after, string expected) =>
        Assert.Equal(expected.Split('|').Order(StringComparer.Ordinal), Changes(Query("t: T") + before, Query("t: T") + after));

    [Theory]
    [InlineData("input T { a: Int }", "input T { a: Int b: Int }", "TYPE T · input b · property added · compatible")]
    [InlineData("input T { a: Int }", "input T { a: Int b: Int! }", "TYPE T · input b · property added · breaking")]
    [InlineData("input T { a: Int }", "input T { a: Int b: Int! = 1 }", "TYPE T · input b · property added · compatible")]
    [InlineData("input T { a: Int b: Int }", "input T { a: Int }", "TYPE T · input b · property removed · breaking")]
    [InlineData("input T { a: Int }", "input T { a: Int! }", "TYPE T · input a · required added · breaking")]
    [InlineData("input T { a: Int }", "input T @oneOf { a: Int }", "TYPE T · input · only-one added · breaking")]
    [InlineData("input T @oneOf { a: Int }", "input T { a: Int }", "TYPE T · input · only-one removed · compatible")]
    [InlineData("enum T { A B }", "enum T { A }", "TYPE T · input B · enum-value B removed · breaking")]
    [InlineData("enum T { A }", "enum T { A B }", "TYPE T · input B · enum-value B added · compatible")]
    public void What_the_client_sends_is_compared_as_a_request(string before, string after, string expected) =>
        Assert.Equal(expected, Assert.Single(Changes(Query("t(x: T): Int") + before, Query("t(x: T): Int") + after)));

    [Fact]
    public void A_type_that_may_be_one_more_is_risky_and_one_less_breaks()
    {
        const string Two = Film + " type Shop { id: ID! } union Found = Film | Shop";
        const string One = Film + " type Shop { id: ID! } union Found = Film";

        Assert.Equal(["TYPE Found · output [oneOf] Shop · member Shop removed · breaking"], Changes(Query("f: Found s: Shop") + Two, Query("f: Found s: Shop") + One));
        Assert.Equal(["TYPE Found · output [oneOf] Shop · member Shop added · risky"], Changes(Query("f: Found s: Shop") + One, Query("f: Found s: Shop") + Two));
    }

    [Fact]
    public void An_object_that_no_longer_implements_an_interface_is_one_less_the_interface_may_be()
    {
        const string Interface = " interface Node { id: ID! }";

        Assert.Equal(
            ["TYPE Film · output · implements Node removed · breaking", "TYPE Node · output [oneOf] Film · member Film removed · breaking"],
            Changes(Query("n: Node f: Film") + Interface + " type Film implements Node { id: ID! }", Query("n: Node f: Film") + Interface + Film));
    }

    [Fact]
    public void An_enumeration_sent_and_read_tells_each_side_apart() =>
        Assert.Equal(
            ["TYPE T · input B · enum-value B added · compatible", "TYPE T · output B · enum-value B added · risky"],
            Changes(Query("t(x: T): T") + "enum T { A }", Query("t(x: T): T") + "enum T { A B }"));

    [Fact]
    public void A_long_default_value_is_shown_cut_and_still_compared_whole()
    {
        static string Defaulting(string value) => Query($"a(x: String = \"{value}\"): Int");
        var alike = new string('x', 5000);

        Assert.Empty(Changes(Defaulting(alike), Defaulting(alike)));
        var changes = Compared(Defaulting(alike + "a"), Defaulting(alike + "b")).Changes;
        Assert.Equal(["added", "removed"], changes.Select(change => change.Sign).Order(StringComparer.Ordinal));
        Assert.All(changes, change => Assert.Equal("\"" + new string('x', 199) + "…", change.Value));
    }

    [Fact]
    public void A_default_value_is_cut_beyond_200_characters_and_never_inside_one()
    {
        static string Shown(string value) => new Facet(FacetKind.Default, value).Shown();
        var longest = new string('x', 200);

        Assert.Equal(longest, Shown(longest));
        Assert.Equal(longest + "…", Shown(longest + "x"));
        Assert.Equal(new string('x', 199) + "…", Shown(new string('x', 199) + "\U0001F600"));
        var arguments = new GraphQlSchemaDescriptions().Schema(Query($"a(x: String = \"{longest}\" y: Int = 1 z: Int): Int")).Types[0].Fields[0].Arguments;
        Assert.Equal(["\"" + new string('x', 199) + "…", "1", null], arguments.Select(argument => argument.ShownDefault));
        Assert.Equal(longest + "x", new Facet(FacetKind.Type, longest + "x").Shown());
    }

    [Theory]
    [InlineData("Int", "Float", true)]
    [InlineData("[[Int]]", "[[Float]]", true)]
    [InlineData("Int", "[Float]", false)]
    [InlineData("Float", "Int", false)]
    [InlineData("Interval", "Floaterval", false)]
    public void Only_an_Int_is_coerced_and_only_to_a_Float_in_the_same_lists(string from, string to, bool coerced)
    {
        Assert.Equal(coerced, new Facet(FacetKind.Type, from).IsCoercedTo(new Facet(FacetKind.Type, to)));
        Assert.False(new Facet(FacetKind.Type, from).IsCoercedTo(new Facet(FacetKind.Default, to)));
        Assert.False(new Facet(FacetKind.Default, from).IsCoercedTo(new Facet(FacetKind.Type, to)));
    }

    [Fact]
    public void A_type_only_one_version_uses_is_told_by_what_names_it() =>
        Assert.Equal(["QUERY f ·  · operation removed · breaking"], Changes(Query("a: Int f: Film") + Film, Query("a: Int") + Film));

    [Fact]
    public void A_type_no_operation_uses_and_a_type_the_language_declares_change_nothing() =>
        Assert.Empty(Changes(Query("a: ID") + Film, Query("a: ID")));

    [Fact]
    public void The_operations_are_read_whatever_the_names_of_the_root_types_and_never_twice()
    {
        const string Roots = "schema { query: Q mutation: M subscription: S } ";

        Assert.Equal(
            ["MUTATION m · output · type Int removed · breaking", "MUTATION m · output · type String added · risky", "SUBSCRIPTION s ·  · operation removed · breaking"],
            Changes(Roots + "type Q { q: Q } type M { m: Int } type S { s: Int t: Int }", Roots + "type Q { q: Q } type M { m: String } type S { t: Int }"));
        Assert.Equal(
            ["QUERY b ·  · operation removed · breaking"],
            Changes("schema { query: Q } type Q { q: Q b: Int }", "schema { query: Q } type Q { q: Q }"));
    }

    [Theory]
    // The order of the members, the extensions, the descriptions, the comments and the commas.
    [InlineData("type Query { a(x: Int, y: Int): T b: Int } type T { c: Int d: Int }", "type T { d: Int, c: Int } type Query { b: Int } extend type Query { \"dit\" a(y: Int x: Int): T } # fin")]
    [InlineData("type Query { a: T } enum T { A B }", "enum T { B } extend enum T { A } type Query { a: T }")]
    [InlineData("type Query { a: U } union U = A | B type A { a: Int } type B { b: Int }", "type Query { a: U } union U = B extend union U = A type B { b: Int } type A { a: Int }")]
    // The reason of a deprecation, another directive, the rule of a scalar.
    [InlineData("type Query { a: Int @deprecated }", "type Query { a: Int @deprecated(reason: \"b\") }")]
    [InlineData("type Query { a: Int }", "directive @auth on FIELD_DEFINITION type Query { a: Int @auth }")]
    [InlineData("type Query { a: Url } scalar Url", "type Query { a: Url } scalar Url @specifiedBy(url: \"https://acme.example\")")]
    // The fields of a default value have no order.
    [InlineData("type Query { a(x: T = {b: 1, c: {d: 2, e: 3}}): Int } input T { b: Int c: C } input C { d: Int e: Int }", "type Query { a(x: T = {c: {e: 3, d: 2}, b: 1}): Int } input T { b: Int c: C } input C { d: Int e: Int }")]
    [InlineData("type Query { a(x: [T] = [{b: 1, c: 2}]): Int } input T { b: Int c: Int }", "type Query { a(x: [T] = [{c: 2, b: 1}]): Int } input T { b: Int c: Int }")]
    public void What_says_the_same_thing_changes_nothing_and_has_the_same_print(string before, string after)
    {
        Assert.Empty(Changes(before, after));
        Assert.Equal(Identified(before)?.Print, Identified(after)?.Print);
    }

    [Fact]
    public void The_order_of_the_values_of_a_list_by_default_counts() =>
        Assert.Equal(2, Changes(Query("a(x: [Int] = [1, 2]): Int"), Query("a(x: [Int] = [2, 1]): Int")).Count);

    [Fact]
    public void A_type_that_is_not_declared_is_told_as_not_compared_on_each_side_it_is_used()
    {
        var compared = Compared(Query("p(x: Place): Place") + "scalar Place", Query("p(x: Place): Place"));

        Assert.Empty(compared.Changes);
        Assert.Equal([("TYPE Place", "output", "undeclared"), ("TYPE Place", "input", "undeclared")], compared.NotCompared.Select(place => (place.Operation, place.Part, place.Kind)));
        Assert.Equal(2, Compared(Query("p(x: Place): Place"), Query("p(x: Place): Place")).NotCompared.Count);
    }

    [Fact]
    public void A_type_that_changes_is_told_with_each_operation_that_leads_to_it_in_either_version()
    {
        const string Types = " type Shop { film: Film } type Film { shop: Shop rating: Int } input In { x: Int }";

        var reached = Compared(
            Query("film: Film shop: Shop shops: [Shop!]! gone: Film none(x: In): Int") + Types,
            Query("film: Film shop: Shop shops: [Shop!]! come: Shop none(x: In): Int") + Types.Replace(" rating: Int", string.Empty, StringComparison.Ordinal)).Reached;

        var type = Assert.Single(reached);
        Assert.Equal("TYPE Film", type.Type);
        Assert.Equal(["QUERY come", "QUERY film", "QUERY gone", "QUERY shop", "QUERY shops"], type.Operations);
        Assert.Empty(Compared(Query("a: Int b: Int"), Query("a: Int")).Reached);
    }

    [Theory]
    [InlineData("# microcksId: films-graph : 1.0.0\n", "films-graph", "1.0.0")]
    [InlineData("\n  #microcksId:films-graph:2.0.0 \n# microcksId: other : 3\n", "films-graph", "2.0.0")]
    [InlineData("# microcksId: films-graph\n", "", "")]
    [InlineData("# microcksId: : 1.0.0\n", "", "")]
    [InlineData("# microcksId: films-graph :\n", "", "")]
    [InlineData("# films-graph : 1.0.0\n", "", "")]
    // A description is no comment.
    [InlineData("\"\"\"\nmicrocksId: films-graph : 1.0.0\n\"\"\"\n", "", "")]
    public void A_schema_is_known_by_the_comment_Microcks_asks_of_it(string heading, string name, string version)
    {
        var identified = new ContractIdentities(ProposedGraphQlPass.Shapes()).Identify(heading + "type Query { a: Int }")!;

        Assert.Equal((name, version, true, false), (identified.Name, identified.Version, identified.OfGraphQl, identified.OfEvents));
        Assert.Empty(identified.Operations);
    }

    [Theory]
    [InlineData("openapi: 3.0.3\ninfo: {title: a, version: '1'}\npaths: {}\n")]
    [InlineData("asyncapi: '2.6.0'\ninfo: {title: a, version: '1'}\nchannels: {}\n")]
    public void Another_contract_is_no_schema(string text) => Assert.False(new ContractIdentities(ProposedGraphQlPass.Shapes()).Identify(text)!.OfGraphQl);

    [Theory]
    [InlineData("type Query {")]
    [InlineData("hello")]
    public void A_text_that_is_no_schema_is_no_contract(string text) => Assert.Null(new ContractIdentities(ProposedGraphQlPass.Shapes()).Identify(text));

    private static string Query(string fields) => $"type Query {{ {fields} }} ";

    private static IdentifiedContract? Identified(string schema) => new ContractIdentities(ProposedGraphQlPass.Shapes()).Identify(schema);

    private static ContractCompatibilityViewModel Compared(string current, string proposed) =>
        ContractCompatibilityViews.Classify(ProposedGraphQlPass.Shapes(), current, proposed);

    private static IReadOnlyList<string> Changes(string current, string proposed) =>
        [.. Compared(current, proposed).Changes.Select(change => $"{change.Operation} · {string.Join(' ', (string[])[change.Part, .. change.Location])} · {string.Join(' ', ((string[])[change.Kind, change.Value, change.Sign]).Where(word => word.Length > 0))} · {change.Verdict}").Order(StringComparer.Ordinal)];
}
