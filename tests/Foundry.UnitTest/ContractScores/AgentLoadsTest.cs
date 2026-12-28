using System.Diagnostics;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Infrastructure.ContractScores;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What is too heavy for an agent, each threshold at its frontier, on the text of a contract; and what it does not see as heavy.</summary>
public sealed class AgentLoadsTest
{
    private const string Row = "{ type: object, properties: { name: { type: string } } }";

    // A row is 10 tokens: {"name":"…"} is 2 + 8 + 28 characters, rounded up.
    private const string TenTokens = "{ type: object, properties: { name: { type: string, enum: [abcdefghijklmnopqrstuvwxyz] } } }";

    [Theory]
    [InlineData(100, false)]
    [InlineData(101, true)]
    public void A_body_of_more_than_a_hundred_fields_is_too_heavy(int fields, bool heavy) =>
        Assert.Equal(heavy ? new SentBody(fields, 1) : null, Sent(ObjectOf(fields)));

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    public void A_body_of_more_than_five_levels_is_too_heavy(int levels, bool heavy) =>
        Assert.Equal(heavy ? new SentBody(1, levels) : null, Sent(Nested(levels)));

    [Theory]
    [InlineData("allOf: [{0}, {1}, {{ required: [f0] }}], properties: {{ own: {{ type: string }} }}", 102)] // The 59 are among the 101.
    [InlineData("oneOf: [{0}, {1}]", 101)]
    [InlineData("anyOf: [{1}, {0}, {{ type: 'null' }}]", 101)]
    [InlineData("type: array, items: {0}", 101)]
    [InlineData("type: object, properties: {{ all: {0}, id: {{ type: string, readOnly: true }} }}", 101)]
    [InlineData("type: object, additionalProperties: {0}", 101)]
    public void The_fields_of_a_composed_body_are_those_one_call_may_give(string schema, int fields) =>
        Assert.Equal(fields, Sent("{ " + string.Format(null, schema, ObjectOf(101), ObjectOf(59)) + " }")?.Fields);

    [Fact]
    public void The_largest_of_the_media_types_is_the_one_weighed() => Assert.Equal(101, Heavy(
        $"post: {{ requestBody: {{ content: {{ application/xml: {{ schema: {ObjectOf(101)} }}, application/json: {{ schema: {ObjectOf(2)} }} }} }}, responses: {{ '201': {{}} }} }}").Sent?.Fields);

    [Theory]
    [InlineData("type: array, items: {0}", "", true)]
    [InlineData("type: array, maxItems: 5, items: {0}", "", false)]
    [InlineData("type: array, items: {0}", "{ name: page, in: query, schema: { type: integer, maximum: 9 } }", true)]
    [InlineData("type: array, items: {0}", "{ name: $top, in: query, schema: { type: integer } }", true)]
    [InlineData("type: array, items: {0}", "{ name: $top, in: query, schema: { type: integer, maximum: 9 } }", false)]
    [InlineData("type: array, items: {0}", "{ name: Page-Size, in: query, schema: { type: integer, exclusiveMaximum: 9 } }", false)]
    [InlineData("type: array, items: {0}", "{ name: limit, in: query, schema: { type: integer, enum: [10, 20] } }", false)]
    [InlineData("type: array, items: {0}", "{ name: 'page[limit]', in: query, schema: { description: The rows, allOf: [{ type: integer, maximum: 9 }] } }", false)]
    [InlineData("type: array, items: {0}", "{ name: take, in: query, schema: { type: integer, maximum: 9 } }", false)]
    [InlineData("type: array, items: {0}", "{ name: size, in: query, schema: { type: integer, maximum: 9 } }", true)]
    [InlineData("type: array, items: {0}", "{ name: page, in: query, schema: { type: integer } }, { name: size, in: query, schema: { type: integer, maximum: 9 } }", false)]
    [InlineData("allOf: [{{ allOf: [{{ type: object, properties: {{ rows: {{ type: array, items: {0} }} }} }}] }}]", "", true)]
    [InlineData("type: object, properties: {{ rows: {{ type: array, items: {0} }}, total: {{ type: integer }} }}", "", true)]
    [InlineData("type: object, properties: {{ rows: {{ type: array, maxItems: 5, items: {0} }} }}", "", false)]
    [InlineData("allOf: [{{ type: object, properties: {{ next: {{ type: string }} }} }}, {{ type: object, properties: {{ rows: {{ type: array, items: {0} }} }} }}]", "", true)]
    [InlineData("type: object, properties: {{ rows: {{ type: array, items: {0} }}, links: {{ type: array, items: {0} }} }}", "", false)]
    [InlineData("type: object, properties: {{ names: {{ type: array, items: {{ type: string }} }} }}", "", false)]
    [InlineData("type: object, properties: {{ name: {{ type: string }} }}", "", false)]
    public void A_list_without_a_maximum_is_told(string schema, string parameter, bool told) =>
        Assert.Equal(told ? ["write-maximum"] : [], Corrections(Get("/rows", string.Format(null, schema, Row), parameter)));

    [Fact]
    public void A_maximum_beyond_any_number_is_a_maximum() =>
        Assert.Equal(["lower-maximum"], Corrections(Get("/rows", "type: array, items: " + Row, "{ name: limit, in: query, schema: { type: integer, maximum: 1.0e+30 } }")));

    // OpenAPI: a parameter the operation declares again replaces the one of its path.
    [Theory]
    [InlineData("maximum: 9", "maximum: 100000", "lower-maximum")]
    [InlineData("maximum: 9", "minimum: 1", "write-maximum")]
    [InlineData("maximum: 100000", "maximum: 9", null)]
    public void The_parameter_of_the_operation_replaces_the_one_of_its_path(string ofPath, string ofOperation, string? told) => Assert.Equal(
        told is null ? [] : [told],
        Corrections($"/rows: {{ parameters: [{{ name: limit, in: query, schema: {{ type: integer, {ofPath} }} }}], get: {{ parameters: [{{ name: limit, in: query, schema: {{ type: integer, {ofOperation} }} }}], responses: {{ '200': {{ content: {{ application/json: {{ schema: {{ type: array, items: {Row} }} }} }} }} }} }} }}"));

    // The flat choice has more fields, the other one too many levels: a caller may take either.
    [Fact]
    public void What_is_too_deep_is_told_beside_a_flatter_choice()
    {
        Assert.Equal(new SentBody(2, 6), Sent($"{{ oneOf: [{Nested(6)}, {ObjectOf(2)}] }}"));
        Assert.Equal(new SentBody(2, 6), Heavy(
            $"post: {{ requestBody: {{ content: {{ application/json: {{ schema: {Nested(6)} }}, application/xml: {{ schema: {ObjectOf(2)} }} }} }}, responses: {{ '201': {{}} }} }}").Sent);
    }

    [Fact]
    public void One_resource_and_its_lines_are_not_a_list()
    {
        const string Held = "type: object, properties: { lines: { type: array, items: " + Row + " } }";

        Assert.Empty(Corrections(Get("/orders/{orderId}", Held)));
        Assert.Equal(["write-maximum"], Corrections(Get("/orders/{orderId}/lines", Held)));
        Assert.Equal(["write-maximum"], Corrections(Get("/orders/{orderId}", "type: array, items: " + Row)));
    }

    [Fact]
    public void Only_the_success_of_a_GET_is_read_as_a_list()
    {
        const string List = "{ content: { application/json: { schema: { type: array, items: { type: string } } } } }";

        Assert.Empty(Corrections($"/rows: {{ post: {{ responses: {{ '200': {List} }} }}, get: {{ responses: {{ '200': {{}}, '400': {List} }} }} }}"));
    }

    [Theory]
    [InlineData(1000, false)]
    [InlineData(1001, true)]
    public void A_full_page_of_more_than_ten_thousand_tokens_is_too_long(int maximum, bool told) => Assert.Equal(
        told ? ["lower-maximum"] : [],
        Corrections(Get("/rows", $"type: array, maxItems: {maximum}, items: {TenTokens}")));

    [Fact]
    public void The_smallest_maximum_the_contract_writes_is_the_one_of_a_page() =>
        Assert.Empty(Corrections(Get("/rows", $"type: array, maxItems: 5000, items: {TenTokens}", "{ name: limit, in: query, schema: { type: integer, maximum: 1000 } }")));

    [Theory]
    [InlineData(1, 10_001, 100)]
    [InlineData(100, 101, 100)]
    [InlineData(101, 100, 50)]
    [InlineData(490, 21, 20)]
    [InlineData(10_000, 2, 1)]
    [InlineData(10_001, 1, null)]
    public void The_suggested_maximum_keeps_a_page_short(int rowTokens, int tooMany, int? suggested)
    {
        var list = new ReadList(rowTokens, null);

        Assert.Equal((tooMany, suggested), (list.TooManyRows(), list.SuggestedMaximum()));
    }

    [Theory]
    [InlineData("{ type: string }", 5)]
    [InlineData("{ type: integer }", 1)]
    [InlineData("{ type: number }", 1)]
    [InlineData("{ type: boolean }", 2)]
    [InlineData("{ type: string, format: date-time }", 6)]
    [InlineData("{ type: string, format: date }", 3)]
    [InlineData("{ type: string, format: uuid }", 10)]
    [InlineData("{ type: string, format: uri }", 11)]
    [InlineData("{ type: string, enum: [a, abcdefghij] }", 3)]
    [InlineData("{ type: string, example: 'a text of thirty characters !!' }", 8)]
    [InlineData("{ type: string, examples: ['a text of thirty characters !!'] }", 8)]
    [InlineData("{ type: array, items: { type: string } }", 6)]
    [InlineData("{ type: object, properties: { a: { type: string }, b: { type: string, writeOnly: true } } }", 7)]
    [InlineData("{ type: object, properties: { a: { type: string, readOnly: true } } }", 7)]
    public void A_row_without_example_weighs_what_its_schema_tells(string row, int tokens) =>
        Assert.Equal(tokens, Read(Get("/rows", "type: array, items: " + row)).RowTokens);

    [Theory]
    [InlineData("type: array, items: {}", "[aaaaaaaaaaaaaaaaaa, aaaaaaaaaa]", 4)] // 20 and 12 characters, and a comma.
    [InlineData("type: array, items: {}", "[éééééééééééééé]", 4)] // As it is sent, never escaped.
    [InlineData("type: array, items: {}", "[null]", 1)]
    [InlineData("type: array, items: {}", "[]", 5)] // Nothing to weigh: the schema tells.
    [InlineData("type: object, properties: { rows: { type: array, example: [{ name: abcdefghij }], items: { type: object, properties: { name: { type: string } } } } }", "{}", 6)]
    [InlineData("type: object, properties: { total: { type: integer }, rows: { type: array, items: { type: object, properties: { name: { type: string } } } } }", "{ total: 1, rows: [{ name: abcdefghij }] }", 6)]
    public void A_row_weighs_what_the_example_shows(string schema, string example, int tokens) =>
        Assert.Equal(tokens, Read(Get("/rows", schema, example: example)).RowTokens);

    [Fact]
    public void The_heaviest_operation_is_told_first()
    {
        var lines = Lines(
            "/light: { get: { responses: { '200': { content: { application/json: { schema: { type: array, items: { type: integer } } } } } } } }, "
            + "/heavy: { get: { responses: { '200': { content: { application/json: { schema: { type: array, items: { type: string } } } } } } }, "
            + $"post: {{ requestBody: {{ content: {{ application/json: {{ schema: {ObjectOf(101)} }} }} }}, responses: {{}} }}, "
            + $"put: {{ requestBody: {{ content: {{ application/json: {{ schema: {ObjectOf(102)} }} }} }}, responses: {{}} }} }}");

        Assert.Equal(["PUT /heavy", "POST /heavy"], lines[0].Where.First.Select(one => one.Operation));
        Assert.Equal(["GET /heavy", "GET /light"], lines[1].Where.First.Select(one => one.Operation));
    }

    [Fact]
    public void The_first_fifty_operations_are_kept_and_all_are_counted()
    {
        var where = Assert.Single(Lines(string.Join(", ", Enumerable.Range(0, 60).Select(path => Get("/rows" + path, "type: array, items: " + Row))))).Where;

        Assert.Equal((60, 50), (where.Count, where.First.Count));
    }

    [Fact]
    public void A_schema_that_holds_itself_is_counted_once() => Assert.Equal(new SentBody(101, 2), Sent(
        "{ $ref: '#/components/schemas/Node' }",
        $"Node: {{ type: object, properties: {{ next: {{ $ref: '#/components/schemas/Node' }}, all: {ObjectOf(101)} }} }}"));

    // Read from either side, an order and its customer hold one another once.
    [Fact]
    public void Two_schemas_that_hold_one_another_weigh_the_same_whichever_is_read_first()
    {
        var schemas = $"Order: {{ type: object, properties: {{ customer: {{ $ref: '#/components/schemas/Customer' }}, all: {ObjectOf(60)} }} }}, Customer: {{ type: object, properties: {{ orders: {{ type: array, items: {{ $ref: '#/components/schemas/Order' }} }}, all: {ObjectOf(50)} }} }}";
        static string Post(string path, string schema) => $"/{path}: {{ post: {{ requestBody: {{ content: {{ application/json: {{ schema: {{ $ref: '#/components/schemas/{schema}' }} }} }} }}, responses: {{ '201': {{}} }} }} }}";

        Assert.Equal([110, 110], Assert.Single(Lines(Post("a", "Order") + ", " + Post("b", "Customer"), schemas)).Where.First.Select(one => one.Load.Sent!.Fields));
    }

    // Each schema holds the next one twice: 2^40 fields, if they were all read.
    [Fact]
    public void A_trapped_contract_is_weighed_in_no_time()
    {
        var schemas = string.Join(", ", Enumerable.Range(0, 40).Select(link =>
            $"a{link}: {{ type: object, properties: {{ l: {{ $ref: '#/components/schemas/a{link + 1}' }}, r: {{ $ref: '#/components/schemas/a{link + 1}' }} }} }}")) + ", a40: { type: string }";
        var paths = string.Join(", ", Enumerable.Range(0, 100).Select(path =>
            $"/rows{path}: {{ post: {{ requestBody: {{ content: {{ application/json: {{ schema: {{ type: object, properties: {{ x: {{ $ref: '#/components/schemas/a0' }} }} }} }} }} }}, responses: {{ '201': {{}} }} }} }}"));
        var watch = Stopwatch.StartNew();

        Assert.Equal(100, Assert.Single(Lines(paths, schemas)).Where.Count);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"It took {watch.Elapsed}.");
    }

    private static string ObjectOf(int fields) =>
        "{ type: object, properties: { " + string.Join(", ", Enumerable.Range(0, fields).Select(field => $"f{field}: {{ type: string }}")) + " } }";

    private static string Nested(int levels) =>
        string.Concat(Enumerable.Repeat("{ type: object, properties: { a: ", levels)) + "{ type: string }" + string.Concat(Enumerable.Repeat(" } }", levels));

    private static string Get(string path, string schema, string parameter = "", string? example = null) =>
        $"'{path}': {{ get: {{ parameters: [{parameter}], responses: {{ '200': {{ content: {{ application/json: {{ schema: {{ {schema} }}{(example is null ? "" : ", example: " + example)} }} }} }} }} }} }}";

    private static SentBody? Sent(string schema, string schemas = "") =>
        Lines($"/rows: {{ post: {{ requestBody: {{ content: {{ application/json: {{ schema: {schema} }} }} }}, responses: {{ '201': {{}} }} }} }}", schemas) is [var line] ? Assert.Single(line.Where.First).Load.Sent : null;

    private static OperationLoad Heavy(string path) => Assert.Single(Assert.Single(Lines("/rows: { " + path + " }")).Where.First).Load;

    private static ReadList Read(string paths) => Assert.IsType<ReadList>(Assert.Single(Assert.Single(Lines(paths)).Where.First).Load.Read);

    private static IEnumerable<string> Corrections(string paths) => Lines(paths).Select(line => line.Correction);

    private static IReadOnlyList<Overload> Lines(string paths, string schemas = "")
    {
        var contract = $"openapi: 3.1.0\ninfo: {{ title: Rows, version: '1' }}\npaths: {{ {paths} }}\ncomponents: {{ schemas: {{ {schemas} }} }}\n";
        var read = Assert.IsType<ContractToScore>(ContractScoresModule.Readings().Read(contract, TestContext.Current.CancellationToken));
        return ScoringGrid.Appraise(read).Advice.Overloads;
    }
}
