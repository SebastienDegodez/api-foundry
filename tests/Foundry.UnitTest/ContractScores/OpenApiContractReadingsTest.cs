using Foundry.Domain.ContractScores;
using Foundry.Infrastructure.ContractScores;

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
        var fields = Read(Shared).Exchanges.Fields.All;

        Assert.Equal(9, fields.Count);
        Assert.Equal(2, fields.Count(field => field.Described));
        Assert.Equal(
            ["enum", "maxLength", "properties"],
            fields.Where(field => field.Schema.Items is null).SelectMany(field => field.Schema.Keywords.Names.Where(name => name != "additionalProperties")).Distinct().Order(StringComparer.Ordinal));
        Assert.Single(fields, field => field.Schema.Keywords.Names.Contains("additionalProperties"));
    }

    [Fact]
    public void A_shared_response_counts_in_each_operation_that_answers_it()
    {
        var read = Read(Shared);

        Assert.Equal(3, read.Exchanges.Contents.All.Count);
        Assert.Equal(["Read an item", "Change an item"], read.Wording.Operations.All.Select(operation => operation.Text));
        Assert.Null(read.Wording.Presentation);
    }

    [Theory]
    [InlineData("application/json: { schema: { type: integer }, example: 3 }", true, true)]
    [InlineData("application/json: { schema: { type: integer }, example: three }", true, false)]
    [InlineData("application/json: { schema: { type: integer } }", true, false)]
    [InlineData("application/json: { schema: { type: integer, example: 3 } }", true, true)]
    [InlineData("application/json: { schema: { type: integer, examples: [3, 4] } }", true, true)]
    [InlineData("application/json: { schema: { type: integer }, examples: { good: { value: 3 }, bad: { value: three } } }", true, false)]
    [InlineData("application/json: { schema: { type: string, format: date }, example: tomorrow }", true, false)]
    [InlineData("application/json: { schema: { type: string, pattern: '(' }, example: a }", true, false)]
    [InlineData("application/json: { example: 3 }", false, true)]
    [InlineData("application/problem+json: {}", false, false)]
    [InlineData("application/json: { schema: { type: object, properties: { next: { type: [string, 'null'], enum: [pay, null] }, steps: { type: array, items: { type: [integer, 'null'] } } } }, example: { next: null, steps: [1, null] } }", true, true)]
    [InlineData("application/json: { schema: { type: object, properties: { next: { type: string } } }, example: { next: null } }", true, false)]
    [InlineData("text/csv: { example: 'a;b' }", true, true)]
    [InlineData("text/csv: { schema: { type: object }, example: 'a;b' }", true, true)]
    [InlineData("image/png: {}", true, false)]
    public void A_content_has_a_schema_and_an_example_it_accepts_or_not(string content, bool schema, bool example)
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

        Assert.Equal([new ContractContent(schema, example)], read.Exchanges.Contents.All);
    }

    [Theory]
    [InlineData("asyncapi: 3.0.0")]
    [InlineData("openapi: 3.0.3\npaths: [")]
    [InlineData("")]
    [InlineData("openapi: 3.0.3\ninfo: { title: A, version: '1' }\npaths: { /a: { get: { responses: { '200': { $ref: 'https://elsewhere.test/a.yaml' } } } } }")]
    public void A_text_that_is_no_readable_OpenAPI_contract_is_not_read(string text) => Assert.Null(new OpenApiContractReadings().Read(text));

    [Fact]
    public void A_contract_without_anything_is_read() =>
        Assert.Empty(Read("openapi: 3.1.0\ninfo: { title: A, version: '1' }").Wording.Operations.All);

    private static ContractToScore Read(string text) => Assert.IsType<ContractToScore>(new OpenApiContractReadings().Read(text));
}
