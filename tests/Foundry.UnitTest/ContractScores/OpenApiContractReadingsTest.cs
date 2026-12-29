using Foundry.Application.ContractAudits;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What the parser reads of an OpenAPI contract for its score, where the documents of the scenarios do not go.</summary>
public sealed class OpenApiContractReadingsTest
{
    private const string Shared = """
        openapi: 3.1.0
        info: { title: Stock, version: "1" }
        paths:
          /items/{id}:
            parameters:
              - $ref: '#/components/parameters/Id'
              - { name: filter, in: query, description: Which ones, content: { application/json: { schema: { type: object, properties: { size: { type: integer } } } } } }
            get:
              description: Read an item
              responses:
                '200': { $ref: '#/components/responses/Item' }
                '404': { $ref: '#/components/responses/Item' }
            put:
              summary: ' '
              description: Change an item
              requestBody: { $ref: '#/components/requestBodies/Change' }
              responses:
                '204': { description: Done }
        components:
          parameters:
            Id: { name: id, in: path, required: true, schema: { type: string } }
          requestBodies:
            Change:
              content:
                application/json: { schema: { type: object, properties: { label: { type: [string, 'null'], maxLength: 10 } } } }
          responses:
            Item:
              description: An item
              content:
                application/json: { schema: { $ref: '#/components/schemas/Item' } }
          schemas:
            Item:
              type: object
              properties:
                parent: { $ref: '#/components/schemas/Item', description: The one it is in }
                tags: { type: array, items: { type: object, properties: { colour: { enum: [red, blue] } } } }
                extra: { type: object, additionalProperties: true }
                prices: { type: object, additionalProperties: { type: number } }
            Children: { type: array, items: { $ref: '#/components/schemas/Children' } }
        """;

    // Each field once where it is declared, however many operations refer to it: id, filter, size, label, parent, tags, colour, extra, prices.
    [Fact]
    public void A_shared_field_counts_once_and_a_schema_of_itself_ends()
    {
        var fields = Read(Shared).Calls().Use.Exchanges.Fields.All;

        Assert.Equal(9, fields.Count);
        Assert.Equal(2, fields.Count(field => field.Wording.Described));
        Assert.Equal(
            ["enum", "maxLength", "properties"],
            fields.Where(field => field.Schema.Items is null).SelectMany(field => field.Schema.Keywords.Names.Where(name => name != "additionalProperties")).Distinct().Order(StringComparer.Ordinal));
        Assert.Single(fields, field => field.Schema.Keywords.Names.Contains("additionalProperties"));
    }

    [Fact]
    public void A_shared_response_counts_in_each_operation_that_answers_it()
    {
        var read = Read(Shared);

        Assert.Equal(3, read.Calls().Use.Exchanges.Contents.All.Count);
        Assert.Equal(["Read an item", "Change an item"], read.Calls().Wording.Operations.All.Select(operation => operation.Words.Text.Shown()));
        Assert.Null(read.Calls().Wording.Presentation.Purpose);
    }

    [Theory]
    [InlineData("application/json: { schema: { type: integer }, example: 3 }", true)]
    [InlineData("application/json: { schema: { type: integer }, example: three }", false)]
    [InlineData("application/json: { schema: { type: integer } }", false)]
    [InlineData("application/json: { schema: { type: integer, example: 3 } }", true)]
    [InlineData("application/json: { schema: { type: integer, examples: [3, 4] } }", true)]
    [InlineData("application/json: { schema: { type: integer }, examples: { good: { value: 3 }, bad: { value: three } } }", false)]
    [InlineData("application/json: { schema: { type: string, format: date }, example: tomorrow }", false)]
    [InlineData("application/json: { schema: { type: string, pattern: '(' }, example: a }", false)]
    [InlineData("application/json: { example: 3 }", true)]
    [InlineData("application/problem+json: {}", false)]
    [InlineData("application/json: { schema: { type: object, properties: { next: { type: [string, 'null'], enum: [pay, null] }, steps: { type: array, items: { type: [integer, 'null'] } } } }, example: { next: null, steps: [1, null] } }", true)]
    [InlineData("application/json: { schema: { type: object, properties: { next: { type: string } } }, example: { next: null } }", false)]
    [InlineData("text/csv: { example: 'a;b' }", true)]
    [InlineData("text/csv: { schema: { type: object }, example: 'a;b' }", true)]
    [InlineData("image/png: {}", false)]
    [InlineData("application/json:", false)]
    [InlineData("application/json: { schema: { type: integer }, examples: { later: { summary: later }, empty: } }", false)]
    [InlineData("text/csv: { examples: { later: { summary: later } } }", false)]
    [InlineData("application/x-ndjson: { schema: { type: object }, example: '{}' }", true)]
    [InlineData("'application/json; charset=utf-8': { schema: { type: integer }, example: three }", false)]
    [InlineData("'*/*': { schema: { type: integer }, example: three }", false)]
    [InlineData("application/json: { schema: { type: object, required: [name, secret], properties: { name: { type: string }, secret: { type: string, writeOnly: true } } }, example: { name: a } }", true)]
    [InlineData("application/json: { schema: { type: object, required: [name, id], properties: { name: { type: string }, id: { type: string, readOnly: true } } }, example: { name: a } }", false)]
    public void A_content_gives_examples_its_schema_accepts_or_not(string content, bool example)
    {
        var read = Read($$"""
            openapi: 3.1.0
            info: { title: Stock, version: "1" }
            paths:
              /items:
                get:
                  responses:
                    '200': { description: Items, content: { {{content}} } }
            """);

        Assert.Equal([example], read.Calls().Use.Exchanges.Contents.All.Select(content => content.HasConformingExample));
    }

    // A value left empty in YAML is null (#1071); quoted, it is an empty text.
    [Theory]
    [InlineData("type: [string, 'null'], format: uri", "a:", true)]
    [InlineData("type: string", "a:", false)]
    [InlineData("type: string", "a: \"\"", true)]
    [InlineData("type: string", "a: ''", true)]
    [InlineData("type: 'null'", "a: \"\"", false)]
    [InlineData("type: string", "a: !!str", true)]
    [InlineData("type: 'null'", "a: &nothing", true)]
    [InlineData("type: array, items: { type: 'null' }", "a: [~, null]", true)]
    [InlineData("type: array, items: { type: 'null' }", "a:\n                    -\n                    -", true)]
    [InlineData("const: ", "a:", true)]
    [InlineData("const: ", "a: \"\"", false)]
    [InlineData("enum: [pay, ~]", "a:", true)]
    [InlineData("enum: [pay, ]", "a: ~", false)]
    [InlineData("enum: [{ b: }]", "a: { b: ~ }", true)]
    public void A_value_left_empty_in_an_example_or_a_schema_is_null(string schema, string example, bool conforms)
    {
        var read = Read($$"""
            openapi: 3.1.0
            info: { title: Stock, version: "1" }
            paths:
              /items:
                get:
                  responses:
                    '200':
                      description: Items
                      content:
                        application/json:
                          schema: { type: object, properties: { a: { {{schema}} } } }
                          example:
                            {{example}}
            """);

        Assert.Equal([conforms], read.Calls().Use.Exchanges.Contents.All.Select(content => content.HasConformingExample));
    }

    [Theory]
    [InlineData("examples: { empty: { value: { a: } } }", true)]
    [InlineData("examples: { empty: { value: { a: '' } } }", false)]
    [InlineData("examples: { value: { value: { a: } } }", true)]
    [InlineData("schema: { type: object, properties: { a: { type: 'null' } }, examples: [{ a: }] }", true)]
    [InlineData("schema: { type: object, properties: { a: { type: 'null' }, example: { type: string } }, example: { a: , example: '' } }", true)]
    public void Each_way_to_give_an_example_reads_its_empty_values(string content, bool conforms)
    {
        var schema = content.StartsWith("schema", StringComparison.Ordinal) ? string.Empty : "schema: { type: object, properties: { a: { type: 'null' } } }, ";
        var read = Read($$"""
            openapi: 3.1.0
            info: { title: Stock, version: "1" }
            paths:
              /items:
                get:
                  responses:
                    '200': { description: Items, content: { application/json: { {{schema}}{{content}} } } }
            """);

        Assert.Equal([conforms], read.Calls().Use.Exchanges.Contents.All.Select(one => one.HasConformingExample));
    }

    // The value by default of a variable of a server is a text: left empty, it is an empty one.
    [Theory]
    [InlineData("")]
    [InlineData("''")]
    public void A_variable_of_a_server_left_empty_adds_nothing_to_its_address(string byDefault)
    {
        var read = Read($$"""
            openapi: 3.1.0
            info: { title: Stock, version: "1" }
            servers: [{ url: 'https://stock.example.test/{base}', variables: { base: { default: {{byDefault}} } } }]
            paths: { /items: { get: { responses: { '200': { description: Items } } } } }
            """);

        Assert.Empty(read.Calls().Use.Calls.Entry.Servers.Complete().Unmet);
    }

    [Fact]
    public void A_field_only_answered_is_not_asked_of_the_example_of_a_request()
    {
        var read = Read("""
            openapi: 3.0.3
            info: { title: Stock, version: "1" }
            paths:
              /items:
                post:
                  requestBody: { content: { application/json: { schema: { $ref: '#/components/schemas/Item' }, example: { name: a } } } }
                  responses:
                    '201': { description: Kept, content: { application/json: { schema: { $ref: '#/components/schemas/Item' }, example: { name: a } } } }
            components:
              schemas:
                Id: { type: string, readOnly: true }
                Item: { type: object, required: [id, at, name], properties: { id: { $ref: '#/components/schemas/Id' }, at: { type: string, readOnly: true }, name: { type: string } } }
            """);

        Assert.Equal([true, false], read.Calls().Use.Exchanges.Contents.All.Select(content => content.HasConformingExample));
    }

    // Each of these is a contract the catalogue keeps: none may stop the pass.
    [Theory]
    [InlineData("properties: { a: true }")]
    [InlineData("properties: { a: }")]
    [InlineData("properties: { a: { type: string, pattern: '^(a+)+$' } }, example: { a: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa! }")]
    [InlineData("properties: { a: { $ref: '#/components/schemas/Nowhere' } }, example: { a: 1 }")]
    public void An_odd_schema_is_read_and_proves_nothing(string schema)
    {
        var read = Read($$"""
            openapi: 3.1.0
            info: { title: Stock, version: "1" }
            paths: { /items: { get: { responses: { '200': { description: Items, content: { application/json: { schema: { type: object, {{schema}} } } } } } } } }
            components: { parameters: { Empty: }, responses: { Empty: }, requestBodies: { Empty: }, schemas: { Empty: } }
            """);

        Assert.Equal([false], read.Calls().Use.Exchanges.Contents.All.Select(content => content.HasConformingExample));
        Assert.False(Assert.Single(read.Calls().Use.Exchanges.Fields.All).Wording.Described);
    }

    [Fact]
    public void What_the_components_share_counts_once()
    {
        var fields = Read("""
            openapi: 3.1.0
            info: { title: Stock, version: "1" }
            paths:
              /items: { $ref: '#/components/pathItems/Items' }
              /stock: { $ref: '#/components/pathItems/Items' }
              /old: { get: { responses: { '200': { $ref: '#/components/responses/Opaque' }, '404': { $ref: '#/components/responses/Opaque' } } } }
            components:
              pathItems:
                Items: { get: { parameters: [{ name: size, in: query, schema: { $ref: '#/components/schemas/Size' } }], responses: { '204': { description: Done } } } }
              requestBodies:
                Asked: { content: { application/json: { schema: { type: object, properties: { colour: { type: string } } } } } }
                Again: { $ref: '#/components/requestBodies/Asked' }
              responses:
                Opaque: { description: Opaque, content: { application/json: {}, image/png: {} } }
                Again: { $ref: '#/components/responses/Opaque' }
              schemas:
                Size: { type: integer, description: How many }
            """).Calls().Use.Exchanges.Fields;

        Assert.Equal([true, false], fields.All.Select(field => field.Wording.Described).OrderDescending());
        Assert.Single(fields.HiddenContents);
    }

    [Theory]
    [InlineData("{ type: object, additionalProperties: { enum: [a, b] } }", "additionalProperties")]
    [InlineData("{ type: object, patternProperties: { '^x': { type: string } } }", "patternProperties")]
    [InlineData("{ type: object, additionalProperties: {} }", null)]
    public void An_open_object_says_what_it_takes_or_not(string schema, string? keyword) =>
        Assert.Equal(keyword, FieldOf(schema).Schema.Keywords.Names.SingleOrDefault());

    [Theory]
    [InlineData("{ type: [integer, number] }", "number")]
    [InlineData("{ type: [integer, 'null'] }", "integer")]
    [InlineData("{ type: [integer, string] }", null)]
    public void The_type_of_a_field_is_the_one_it_gives(string schema, string? type) => Assert.Equal(type, FieldOf(schema).Schema.Keywords.Type.Name);

    [Fact]
    public void The_fields_of_the_definitions_of_a_schema_are_read() =>
        Assert.Equal(3, Declaring("{ $defs: { Point: { type: object, properties: { x: { type: number } } } }, patternProperties: { '^y': { type: object, properties: { z: { type: number } } } } }").Count);

    // A large contract with an example everywhere: the memory of the pass must not grow with contents × schemas.
    [Fact]
    public void A_large_contract_with_examples_everywhere_is_read_in_little_memory()
    {
        var paths = string.Concat(Enumerable.Range(0, 200).Select(index => $$"""
              /items{{index}}:
                post:
                  requestBody: { content: { application/json: { schema: { $ref: '#/components/schemas/Item{{index}}' }, example: { name: a } } } }
                  responses: { '200': { description: Item, content: { application/json: { schema: { $ref: '#/components/schemas/Item{{index}}' }, example: { name: a } } } } }

            """));
        var schemas = string.Concat(Enumerable.Range(0, 200).Select(index => $$"""
                Item{{index}}: { type: object, properties: { name: { type: string, description: {{new string('d', 400)}} }, colour: { type: string }, size: { type: integer } } }

            """));
        var contract = "openapi: 3.0.3\ninfo: { title: Stock, version: '1' }\npaths:\n" + paths + "components:\n  schemas:\n" + schemas;

        var before = GC.GetAllocatedBytesForCurrentThread();
        var read = Read(contract);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(400, read.Calls().Use.Exchanges.Contents.All.Count(content => content.HasConformingExample));
        Assert.True(allocated < 1_000_000_000, $"{allocated:N0} bytes allocated");
    }

    [Fact]
    public void A_stop_is_heard_between_two_contents()
    {
        using var stopped = new CancellationTokenSource();
        stopped.Cancel();
        Assert.Throws<OperationCanceledException>(() => new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read(Shared, stopped.Token));
    }

    [Theory]
    [InlineData("asyncapi: 3.0.0")]
    [InlineData("openapi: 3.0.3\npaths: [")]
    [InlineData("")]
    [InlineData("openapi: 3.0.3\ninfo: { title: A, version: '1' }\npaths: { /a: { get: { responses: { '200': { $ref: 'https://elsewhere.test/a.yaml' } } } } }")]
    public void A_text_that_is_no_readable_OpenAPI_contract_is_not_read(string text) => Assert.Null(new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read(text, TestContext.Current.CancellationToken));

    [Fact]
    public void A_contract_without_anything_is_read() =>
        Assert.Empty(Read("openapi: 3.1.0\ninfo: { title: A, version: '1' }").Calls().Wording.Operations.All);

    /// <summary>The field declared with this schema.</summary>
    private static ContractField FieldOf(string schema) => Assert.Single(Declaring(schema));

    /// <summary>The fields of a contract that declares one, with this schema.</summary>
    private static IReadOnlyList<ContractField> Declaring(string schema) =>
        Read("openapi: 3.1.0\ninfo: { title: A, version: '1' }\npaths: {}\ncomponents: { schemas: { Item: { type: object, properties: { a: " + schema + " } } } }").Calls().Use.Exchanges.Fields.All;

    private static ContractToScore Read(string text) => Assert.IsType<ContractToScore>(new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read(text, TestContext.Current.CancellationToken));
}
