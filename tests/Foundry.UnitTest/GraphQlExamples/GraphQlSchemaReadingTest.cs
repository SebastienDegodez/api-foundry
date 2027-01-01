using System.Diagnostics;
using System.Text.Json.Nodes;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.GraphQlExamples;

/// <summary>What the queries and the mutations of a GraphQL schema, as teams and strangers write them, are designed from.</summary>
public sealed class GraphQlSchemaReadingTest
{
    private static readonly GeneratedContractReader Reader = new(new OpenApiContractReader());

    // The value a schema gives an argument is the one sent, whatever its type; one element stands for a list of it, null for none.
    [Theory]
    [InlineData("a: Int = 7", """{"a":7}""")]
    [InlineData("a: Float = 1.5", """{"a":1.5}""")]
    [InlineData("a: Boolean = true", """{"a":true}""")]
    [InlineData("a: String = \"l'été\"", """{"a":"l'été"}""")]
    [InlineData("a: E = B", """{"a":"B"}""")]
    [InlineData("a: [Int!] = [1, 2]", """{"a":[1,2]}""")]
    [InlineData("a: [Int!] = 3", """{"a":[3]}""")]
    [InlineData("a: I = {n: 4, e: B}", """{"a":{"n":4,"e":"B"}}""")]
    [InlineData("a: Int! = 7, b: E! = B", """{"a":7,"b":"B"}""")]
    [InlineData("a: E!", """{"a":"A"}""")]
    [InlineData("a: O! = {second: 2}", """{"a":{"second":2}}""")]
    public async Task An_argument_takes_the_value_the_schema_gives_it(string arguments, string variables) =>
        Assert.Equal(variables, Variables(await OnlyAsync($"enum E {{ A B }} input I {{ n: Int e: E }} input O @oneOf {{ first: Int second: Int }} type Query {{ q({arguments}): Int }}"))?.ToJsonString(Plain));

    [Fact]
    public async Task A_null_default_gives_no_value_of_its_own() =>
        Assert.IsAssignableFrom<JsonValue>(Variables(await OnlyAsync("type Query { q(a: Int = null): Int }"))!["a"]);

    [Fact]
    public async Task One_field_alone_of_a_oneOf_input_is_sent() =>
        Assert.Equal(["first"], Members(Variables(await OnlyAsync("input O @oneOf { first: Boolean second: Boolean } type Query { q(a: O!): Int }"))!["a"]));

    [Fact]
    public async Task An_input_that_holds_itself_is_sent_once()
    {
        var sent = Variables(await OnlyAsync("input I { n: Boolean! next: I others: [I!] must: [I!]! } type Query { q(a: I!): Int }"))!["a"]!;

        Assert.Equal(["n", "must"], Members(sent));
        Assert.Empty(sent["must"]!.AsArray());
    }

    // Scalars the schema alone names: their usual names say a format or a number, the others nothing.
    [Theory]
    [InlineData("Date", @"^\d{4}-\d{2}-\d{2}$")]
    [InlineData("DateTime", @"^\d{4}-\d{2}-\d{2}T")]
    [InlineData("UUID", "^[0-9a-f]{8}-")]
    [InlineData("Email", "@")]
    [InlineData("Long", @"^-?\d+$")]
    [InlineData("BigDecimal", @"^-?\d+(\.\d+)?$")]
    public async Task A_scalar_of_the_schema_is_given_what_its_name_says(string scalar, string pattern) =>
        Assert.Matches(pattern, Variables(await OnlyAsync($"scalar {scalar} type Query {{ q(a: {scalar}!): Int }}"))!["a"]!.ToString());

    [Theory]
    [InlineData("a: Int! @constraint(min: 3, max: 9)", "3,9")]
    [InlineData("a: Int! @constraint(exclusiveMin: 3, exclusiveMax: 9)", "4,8")]
    public async Task Only_a_rule_the_schema_writes_gives_bounds(string argument, string bounds)
    {
        var contract = await ReadAsync($"directive @constraint(min: Int, max: Int, exclusiveMin: Int, exclusiveMax: Int) on ARGUMENT_DEFINITION type Query {{ q({argument}): Int }}");

        Assert.Equal(bounds, string.Join(',', GraphQlDesigns.Of(contract, Technique.BoundaryValues).Examples.Stream().Select(example => Variables(example)!["a"]!.ToString())));
    }

    [Fact]
    public async Task What_answers_is_asked_whole_and_what_takes_a_required_argument_is_not()
    {
        var example = await OnlyAsync("""
            type Query { q: Film! }
            type Film { id: ID! cost(currency: String!): Float seen(by: String): Boolean tags: [String!]! prequel: Film! sequel: Film cast: [Actor!]! }
            type Actor { name: String films: [Film!]! first: Film! }
            """);

        Assert.Equal("query q { q { id seen tags sequel { __typename } cast { name films { __typename } } } }", Body(example)["query"]!.GetValue<string>());
        Assert.Equal(["id", "seen", "tags", "sequel", "cast"], Members(Answer(example)));
        Assert.Null(Answer(example)["sequel"]);
        Assert.Equal(["name", "films"], Members(Answer(example)["cast"]![0]));
        Assert.Contains(example.Values().Values, trace => trace.Path.Text == "response.body.data.q.sequel" && trace.Origin().Source == "contract");
        Assert.DoesNotContain(example.Values().Notes, note => note.Path.Text == "response.body.data.q.sequel");
    }

    // A type with nothing to ask is asked by its name, which every type has.
    [Theory]
    [InlineData("type Query { q: Only! } type Only { of(id: ID!): Int }", "query q { q { __typename } }", """{"__typename":"Only"}""")]
    [InlineData("type Query { q: Loop! } type Loop { again: Loop! }", "query q { q { __typename } }", """{"__typename":"Loop"}""")]
    [InlineData("type Query { q: Boolean! }", "query q { q }", null)]
    [InlineData("type Query { q: [E!]! } enum E { A B }", "query q { q }", """["A"]""")]
    [InlineData("type Query { q: U } union U = T type T { e: E } enum E { A }", "query q { q { __typename ...T_1 } } fragment T_1 on T { e }", """{"__typename":"T","e":"A"}""")]
    [InlineData("type Query { q: N } interface N { e: E } type T implements N { e: E } enum E { A }", "query q { q { __typename ...T_1 } } fragment T_1 on T { e }", """{"__typename":"T","e":"A"}""")]
    public async Task An_answer_of_any_kind_is_told(string types, string query, string? answer)
    {
        var example = await OnlyAsync(types);

        Assert.Equal(query, Body(example)["query"]!.GetValue<string>());
        if (answer is not null)
        {
            Assert.Equal(answer, Answer(example).ToJsonString(Plain));
        }
    }

    [Fact]
    public async Task Each_union_of_an_answer_has_a_fragment_of_its_own() =>
        Assert.Equal(
            "query q { q { a { __typename ...T_1 } b { __typename ...T_2 } } } fragment T_1 on T { e } fragment T_2 on T { e }",
            Body(await OnlyAsync("type Query { q: Two } type Two { a: U b: U } union U = T type T { e: E } enum E { A }"))["query"]!.GetValue<string>());

    [Fact]
    public async Task An_interface_nothing_implements_leaves_its_operation_alone_without_example()
    {
        var design = GraphQlDesigns.Of(await ReadAsync("type Query { q: N ok: Boolean } interface N { id: ID }"));

        Assert.Equal(["QUERY ok"], design.Examples.Stream().Select(example => example.Operation().Value));
        Assert.Equal([("QUERY q", GapReason.AnswerNotDescribed)], design.Gaps().Where(gap => gap.Reason() != GapReason.NoConstraint).Select(gap => (gap.Operation().Value, gap.Reason())).Distinct());
    }

    [Fact]
    public async Task A_schema_Microcks_serves_nothing_of_has_no_example_and_says_why()
    {
        var design = GraphQlDesigns.Of(await ReadAsync("schema { query: Reads } type Reads { a: Int } type Subscription { b: Int }"));

        Assert.True(design.Examples.IsEmpty());
        Assert.Equal([GapReason.RootRenamed], design.Gaps().Select(gap => gap.Reason()).Distinct());
    }

    [Fact]
    public async Task Whoever_needs_calls_of_rest_is_refused_a_graphql_schema() =>
        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await Reader.ReadAsync(FilmsGraph.Schema(), Token));

    [Theory]
    [InlineData("type Query {")]
    [InlineData("hello")]
    public async Task A_text_that_is_no_schema_is_refused(string text) =>
        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await Reader.ExampleContractAsync(new ContractDocument("a.graphql", text), Token));

    [Fact]
    public async Task A_schema_without_operation_is_refused() =>
        await Assert.ThrowsAnyAsync<Exception>(async () => await ReadAsync("type Film { id: ID }"));

    // Types that lead to each other a hundred ways would unroll without end: an answer is cut, whole, before it grows.
    [Fact]
    public async Task Types_that_all_lead_to_each_other_give_small_answers_and_quickly()
    {
        var types = string.Join('\n', Enumerable.Range(0, 60).Select(rank => $"type T{rank} {{ id: ID! {string.Join(' ', Enumerable.Range(0, 60).Select(to => $"t{to}: T{to}"))} }}"));
        var clock = Stopwatch.StartNew();

        var design = GraphQlDesigns.Of(await ReadAsync($"type Query {{ {string.Join(' ', Enumerable.Range(0, 60).Select(rank => $"q{rank}: T{rank}"))} }}\n{types}"));

        Assert.Equal(60, design.Examples.Stream().Count());
        Assert.All(design.Examples.Stream(), example => Assert.InRange(example.Exchange().Characters(), 1, 10_000));
        Assert.InRange(clock.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task Past_the_bound_of_a_schema_the_last_operations_have_no_example_and_say_so()
    {
        var fields = string.Join(' ', Enumerable.Range(0, 190).Select(rank => $"f{rank}: Boolean"));

        var design = GraphQlDesigns.Of(await ReadAsync($"type Query {{ {string.Join(' ', Enumerable.Range(0, 230).Select(rank => $"q{rank}: Wide"))} }} type Wide {{ {fields} }}"), Technique.Nominal);

        var kept = design.Examples.Stream().Count();
        Assert.InRange(kept, 1, 229);
        Assert.Equal(230 - kept, design.Gaps().Count(gap => gap.Reason() == GapReason.TooManyExamples));
    }

    [Fact]
    public async Task An_operation_too_wide_for_a_document_has_no_example_and_the_others_keep_theirs()
    {
        var fields = string.Join(' ', Enumerable.Range(0, 1_001).Select(rank => $"f{rank}: Boolean"));

        var design = GraphQlDesigns.Of(await ReadAsync($"type Query {{ wide: Wide ok: Boolean }} type Wide {{ {fields} }}"), Technique.Nominal);

        Assert.Equal(["QUERY ok"], design.Examples.Stream().Select(example => example.Operation().Value));
        Assert.Equal([("QUERY wide", GapReason.TooManyExamples)], design.Gaps().Select(gap => (gap.Operation().Value, gap.Reason())));
    }

    // The examples of the other techniques share what the nominal ones leave.
    [Fact]
    public async Task Past_5_000_operations_each_still_has_its_nominal_example()
    {
        var design = GraphQlDesigns.Of(await ReadAsync($"type Query {{ {string.Join(' ', Enumerable.Range(0, 5_100).Select(rank => $"q{rank}(e: E!): Boolean"))} }} enum E {{ A B }}"));

        Assert.Equal(5_100, design.Examples.Stream().Count(example => example.Technique() == Technique.Nominal));
        Assert.Contains(design.Gaps(), gap => gap.Reason() == GapReason.TooManyExamples && gap.Label().Technique == Technique.EquivalencePartitions);
    }

    [Fact]
    public async Task An_operation_too_wide_takes_nothing_from_those_after_it()
    {
        var fields = string.Join(' ', Enumerable.Range(0, 30_000).Select(rank => $"f{rank}: Boolean"));

        var design = GraphQlDesigns.Of(await ReadAsync($"type Query {{ one: Wide two: Wide three: Wide ok: Boolean }} type Wide {{ {fields} }}"), Technique.Nominal);

        Assert.Equal(["QUERY ok"], design.Examples.Stream().Select(example => example.Operation().Value));
    }

    // What the schema requires and the walk does not unroll is said to complete, never left out in silence.
    [Theory]
    [InlineData("input I { n: Boolean! next: I! } type Query { q(a: I!): Int }", "request.body.variables.a.next")]
    [InlineData("input A { b: B! } input B { c: C! } input C { d: D! } input D { e: E! } input E { f: F! } input F { g: Boolean! } type Query { q(a: A!): Int }", "request.body.variables.a.b.c.d.e.f")]
    [InlineData("input O @oneOf { self: O } type Query { q(a: O!): Int }", "request.body.variables.a")]
    public async Task What_is_required_and_too_deep_is_noted_to_complete(string types, string path) =>
        Assert.Contains((await OnlyAsync(types)).Values().Notes, note => note.Path.Text == path && note.Reason == "RequiredValueToComplete");

    [Fact]
    public async Task What_an_input_of_many_parts_requires_is_noted_to_complete()
    {
        var fields = string.Join(' ', Enumerable.Range(0, 150).Select(rank => $"f{rank}: Boolean!"));

        var example = await OnlyAsync($"input Wide {{ {fields} more: More! }} input More {{ {fields} }} type Query {{ q(a: Wide!): Int }}");

        Assert.Equal(150, Variables(example)!["a"]!.AsObject().Count(field => field.Key != "more"));
        Assert.Contains(example.Values().Notes, note => note.Path.Text.StartsWith("request.body.variables.a.more", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_schema_the_checks_could_not_read_is_refused_with_its_limit_whoever_reads_it()
    {
        var schema = new ContractDocument("a.graphql", FilmsGraph.Heading + "\ntype Query { " + string.Join(' ', Enumerable.Range(0, 20_000).Select(rank => $"q{rank}(e: E!): Boolean")) + " } enum E { "
            + string.Join(' ', Enumerable.Range(0, 3_000).Select(rank => "V" + rank)) + " }");
        var before = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(3_145_728, (await Assert.ThrowsAsync<GraphQlSchemaTooLargeException>(async () => await Reader.ExampleContractAsync(schema, Token))).Characters);

        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 500_000_000);
    }

    [Fact]
    public async Task A_schema_longer_than_what_is_read_is_refused_for_its_size() =>
        await Assert.ThrowsAsync<GraphQlSchemaTooLargeException>(async () => await ReadAsync("type Query { a: Int }\n#" + new string('x', 3_200_000)));

    // Without the line that names it, a text too long to be read is not taken for a schema.
    [Fact]
    public async Task A_text_too_long_that_names_no_API_is_no_contract() =>
        await Assert.ThrowsAsync<ContractNotSupportedException>(async () =>
            await Reader.ExampleContractAsync(new ContractDocument("a.graphql", "type Query { a: Int }\n#" + new string('x', 3_200_000)), Token));

    // Teams join files: a field or a type said twice.
    [Theory]
    [InlineData("type Query { q: Boolean q: Boolean }")]
    [InlineData("type Query { q: Boolean } extend type Query { q: Boolean }")]
    public async Task A_field_said_twice_stops_nothing(string types)
    {
        var refused = await Record.ExceptionAsync(async () => await ReadAsync(types));

        Assert.True(refused is null or ContractNotSupportedException, refused?.ToString());
    }

    [Fact]
    public async Task Endless_names_weigh_as_much_as_they_are_long()
    {
        var fields = string.Join(' ', Enumerable.Range(0, 100).Select(rank => $"{new string('n', 490)}{rank}: Boolean"));

        var design = GraphQlDesigns.Of(await ReadAsync($"type Query {{ wide: Wide ok: Boolean }} type Wide {{ {fields} }}"), Technique.Nominal);

        Assert.Equal(["QUERY ok"], design.Examples.Stream().Select(example => example.Operation().Value));
    }

    private static readonly System.Text.Json.JsonSerializerOptions Plain = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IEnumerable<string> Members(JsonNode? node) => node!.AsObject().Select(member => member.Key);

    private static JsonObject Body(Example example) => JsonNode.Parse(example.Request().Body!.Json)!.AsObject();

    private static JsonObject? Variables(Example example) => Body(example)["variables"]?.AsObject();

    private static JsonNode Answer(Example example) => JsonNode.Parse(example.Response().Payload!.Body!.Json)!["data"]!["q"]!;

    private static async Task<Example> OnlyAsync(string types) => GraphQlDesigns.Of(await ReadAsync(types), Technique.Nominal).Examples.Stream().Single();

    private static async Task<IExampleContract> ReadAsync(string types) =>
        await Reader.ExampleContractAsync(new ContractDocument("a.graphql", FilmsGraph.Heading + "\n" + types), Token);
}
