using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>What the generation reads of an OpenAPI 3.0 or 3.1 contract, on the repository's reference contracts and on small ones.</summary>
public sealed class OpenApiContractReaderTests
{


    [Fact]
    public async Task The_async_reader_reads_the_contract_of_the_document()
    {
        var document = Contracts.Document("reference/delivery-checks/api-pastry-2.0.yaml");

        var read = await new OpenApiContractReader().ReadAsync(document, TestContext.Current.CancellationToken);

        Assert.Equal(ApiIdentity.Of("API Pastry", "2.0"), read.Api);
    }

    private readonly OpenApiContractReader reader = new();

    [Fact]
    public async Task TheReferenceContractGivesItsApiAndItsOperationsInContractOrder()
    {
        var contract = await reader.ReadAsync(Contracts.Document("reference/delivery-checks/api-pastry-2.0.yaml"), TestContext.Current.CancellationToken);

        Assert.Equal(ApiIdentity.Of("API Pastry", "2.0"), contract.Api);
        Assert.Equal(
            ["GET /pastry", "GET /pastry/{name}", "PATCH /pastry/{name}"],
            contract.OperationKeys().Select(key => key.Value));
    }

    [Fact]
    public async Task ParametersRequestBodiesAndResponsesAreMappedWithTheirDeclaredExamples()
    {
        var contract = await reader.ReadAsync(Contracts.Document("reference/delivery-checks/api-pastry-2.0.yaml"), TestContext.Current.CancellationToken);

        var read = contract.Operation(new OperationKey("GET /pastry/{name}"))!.Specification;
        Assert.Equal(["name"], read.Request.Parameters.Names());
        Assert.Equal(new ExampleValue("\"Millefeuille\""), read.Request.Parameters.Schema("name")!.Declared.Example);
        var found = read.Responses.Answering("200")!;
        Assert.Equal(new MediaType("application/json"), found.Content()!.MediaType);
        var pastry = found.Content()!.Body.Schema!;
        Assert.Equal("object", pastry.Type.Name);
        Assert.Equal(["name", "size", "price"], pastry.Structure.Members.Properties.Names());
        Assert.Equal(new ExampleValue("{\"name\":\"Millefeuille\",\"size\":\"L\",\"price\":4.4}"), found.Content()!.Body.Examples.First());
        Assert.Null(read.Responses.Answering("404")!.Content());

        var list = contract.Operation(new OperationKey("GET /pastry"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;
        Assert.Equal("array", list.Type.Name);
        Assert.Equal(["name", "size", "price"], list.Structure.Members.Items!.Structure.Members.Properties.Names());

        var update = contract.Operation(new OperationKey("PATCH /pastry/{name}"))!.Specification;
        Assert.Equal(["name", "size", "price"], update.Request.Body!.Structure.Members.Properties.Names());
    }

    [Fact]
    public async Task AnOperationOfAPathComesInTheOrderTheContractWritesThem()
    {
        var contract = await reader.ReadAsync(Contracts.Of("3.0.3", "  /orders:\n    post: {responses: {\"201\": {description: ok}}}\n    get: {responses: {\"200\": {description: ok}}}\n  /a:\n    delete: {responses: {\"204\": {description: ok}}}\n"), TestContext.Current.CancellationToken);

        Assert.Equal(["POST /orders", "GET /orders", "DELETE /a"], contract.OperationKeys().Select(key => key.Value));
    }

    [Fact]
    public async Task OnlyPathAndQueryParametersAreExampleParametersAPathOneFirst()
    {
        var contract = await reader.ReadAsync(Contracts.Of("3.0.3", """
              /orders/{id}:
                parameters:
                  - {name: id, in: path, required: true, schema: {type: string}}
                  - {name: size, in: query, schema: {type: string}}
                get:
                  parameters:
                    - {name: id, in: header, schema: {type: integer}}
                    - {name: id, in: query, schema: {type: boolean}}
                    - {name: session, in: cookie, schema: {type: string}}
                    - {name: size, in: query, schema: {type: integer}}
                  responses:
                    "200": {description: found}
            """), TestContext.Current.CancellationToken);

        var parameters = contract.Operation(new OperationKey("GET /orders/{id}"))!.Specification.Request.Parameters;

        Assert.Equal(["id", "size"], parameters.Names());
        Assert.Equal("string", parameters.Schema("id")!.Type.Name);
        Assert.Equal("integer", parameters.Schema("size")!.Type.Name);
    }

    [Theory]
    [InlineData("3.0.3", "{type: string, nullable: true}", true)]
    [InlineData("3.1.0", "{type: [string, \"null\"]}", true)]
    [InlineData("3.0.3", "{type: string}", false)]
    [InlineData("3.1.0", "{type: string}", false)]
    public async Task AFieldIsNullableWhenItsContractSaysSo(string version, string schema, bool nullable)
    {
        var contract = await reader.ReadAsync(Contracts.Of(version, $"  /orders:\n    get:\n      responses:\n        \"200\":\n          description: found\n          content:\n            application/json:\n              schema:\n                type: object\n                properties:\n                  status: {schema}\n"), TestContext.Current.CancellationToken);

        var status = contract.Operation(new OperationKey("GET /orders"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!
            .Structure.Members.Properties.Schema("status")!;

        Assert.Equal("string", status.Type.Name);
        Assert.Equal(nullable, status.Type.Declared.Nullable);
    }

    [Fact]
    public async Task TheHeadersAResponseDeclaresAreKeptByStatusInAnyCase()
    {
        var contract = await reader.ReadAsync(Contracts.Of("3.0.3", """
              /orders:
                post:
                  responses:
                    "201":
                      description: created
                      headers:
                        X-Order-Version: {schema: {type: string}}
                    4XX:
                      description: refused
                      headers:
                        X-Refusal: {schema: {type: string}}
            """), TestContext.Current.CancellationToken);
        var responses = contract.Operation(new OperationKey("POST /orders"))!.Specification.Responses;

        Assert.True(responses.DeclaresHeader(responses.Answering("201")!, "x-order-version"));
        Assert.False(responses.DeclaresHeader(responses.Answering("201")!, "x-refusal"));
        Assert.True(responses.DeclaresHeader(responses.Answering("409")!, "X-REFUSAL"));
    }

    [Fact]
    public async Task TheConstraintsOf30AreRead()
    {
        var number = await Property("3.0.3", "{type: number, minimum: 1, maximum: 9.50, exclusiveMaximum: true, multipleOf: 0.25}");
        var text = await Property("3.0.3", "{type: string, format: email, minLength: 3, maxLength: 40, pattern: '^[a-z]+$'}");

        Assert.Equal(new NumericBound(1m, false), number.Range.Minimum);
        Assert.Equal(new NumericBound(9.50m, true), number.Range.Maximum);
        Assert.Equal(0.25m, number.Range.MultipleOf);
        Assert.Equal(new LengthRange(3, 40), text.Length);
        Assert.Equal("^[a-z]+$", text.Pattern);
        Assert.Equal("email", text.Format);
    }

    // PRD E1.2 — a contract of REST with such lengths stopped the generation on an error.
    [Theory]
    [InlineData("minLength: 2000000000")]
    [InlineData("maxLength: 2147483647")]
    [InlineData("minLength: -1")]
    [InlineData("maxLength: -1")]
    public async Task ALengthNoTextHasGivesNoBoundaryValue(string rule) =>
        Assert.Empty(new BoundaryValuesV1().Values(await Property("3.0.3", "{type: string, " + rule + "}")));

    [Fact]
    public async Task TheConstraintsOf31AreReadAndItsExamplesStandForTheExample()
    {
        var number = await Property("3.1.0", "{type: integer, exclusiveMinimum: 0, maximum: 10, examples: [7, 8]}");

        Assert.Equal(new NumericBound(0m, true), number.Range.Minimum);
        Assert.Equal(new NumericBound(10m, false), number.Range.Maximum);
        Assert.Equal(new ExampleValue("7"), number.Declared.Example);
    }

    [Fact]
    public async Task EnumeratedValuesAndASchemaExampleAreKeptAsJsonText()
    {
        var size = await Property("3.0.3", "{type: string, enum: [S, M, \"L\"], example: M}");

        Assert.Equal(new ExampleValue("\"M\""), size.Declared.Example);
        Assert.Equal(["\"S\"", "\"M\"", "\"L\""], size.Enumeration.First(10).Select(value => value.Json));
    }

    [Fact]
    public async Task AllOfIsMergedIntoOneSchemaItsMembersFirst()
    {
        var contract = await reader.ReadAsync(Contracts.Inline("""
            openapi: 3.0.3
            info: {title: Order API, version: "1.3"}
            paths:
              /orders:
                get:
                  responses:
                    "200":
                      description: found
                      content:
                        application/json:
                          schema:
                            allOf:
                              - $ref: '#/components/schemas/Base'
                              - type: object
                                required: [status]
                                properties:
                                  status: {type: string}
            components:
              schemas:
                Base:
                  type: object
                  required: [id]
                  properties:
                    id: {type: string}
            """), TestContext.Current.CancellationToken);

        var order = contract.Operation(new OperationKey("GET /orders"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;

        Assert.Equal("object", order.Type.Name);
        Assert.Equal(["id", "status"], order.Structure.Members.Properties.Names());
        Assert.Equal(["id", "status"], order.Structure.Members.Properties.Required());
    }

    [Fact]
    public async Task ASchemaThatContainsItselfIsReadOnceThenLeftWithoutMembers()
    {
        var contract = await reader.ReadAsync(Contracts.Inline("""
            openapi: 3.0.3
            info: {title: Tree API, version: "1"}
            paths:
              /tree:
                get:
                  responses:
                    "200":
                      description: found
                      content:
                        application/json:
                          schema: {$ref: '#/components/schemas/Node'}
            components:
              schemas:
                Node:
                  type: object
                  properties:
                    name: {type: string}
                    children: {type: array, items: {$ref: '#/components/schemas/Node'}}
            """), TestContext.Current.CancellationToken);

        var node = contract.Operation(new OperationKey("GET /tree"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;
        var inner = node.Structure.Members.Properties.Schema("children")!.Structure.Members.Items!;

        Assert.Equal(["name", "children"], node.Structure.Members.Properties.Names());
        Assert.Equal("object", inner.Type.Name);
        Assert.Empty(inner.Structure.Members.Properties.Names());
    }

    [Theory]
    [InlineData("L-alias")]
    [InlineData("L-merge")]
    [InlineData("L-props")]
    public async Task ALegitimateContractIsReadWhateverItsAliasesMergeKeysAndPropertyNames(string name)
    {
        var contract = await reader.ReadAsync(Contracts.Document($"openapi/legitimate/{name}.yaml"), TestContext.Current.CancellationToken);

        var response = contract.Operation(contract.OperationKeys()[0])!.Specification.Responses.Answering("200")!;
        Assert.NotNull(response.Content());
    }

    [Fact]
    public async Task AMergedKeyIsReadAsIfItWereWrittenWhereItIsUsed()
    {
        var contract = await reader.ReadAsync(Contracts.Document("openapi/legitimate/L-merge.yaml"), TestContext.Current.CancellationToken);

        var content = contract.Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!;

        Assert.Equal("string", content.Body.Schema!.Type.Name);
    }

    [Theory]
    [InlineData("servers: [{url: https://a.test}]")]
    [InlineData("servers: [url: https://a.test]")]
    [InlineData("servers: [{description: main, url: /v1?tenant=a}]")]
    [InlineData("x-links: {home: {docs: [https://a.test/docs]}}")]
    [InlineData("x-hours: {open:day: 08:30:00}")]
    public async Task AContractIsReadWhenATextWrittenInlineWithoutQuotesHoldsAColonOrAQuestionMark(string inline)
    {
        var contract = await reader.ReadAsync(
            Contracts.Inline($"openapi: 3.0.3\ninfo: {{title: a, version: \"1\"}}\n{inline}\npaths:\n  /a:\n    get: {{responses: {{\"200\": {{description: ok}}}}}}\n"),
            TestContext.Current.CancellationToken);

        Assert.Equal(["GET /a"], contract.OperationKeys().Select(key => key.Value));
    }

    [Fact]
    public async Task AnExampleWrittenInlineWithoutQuotesKeepsItsText()
    {
        var contract = await reader.ReadAsync(Contracts.Of("3.0.3", """
              /a:
                get:
                  parameters:
                    - {name: callback, in: query, schema: {type: string}, example: https://a.test/back?step=2}
                    - {name: size, in: query, schema: {type: integer}, example: 12}
                  responses: {"200": {description: ok}}
            """), TestContext.Current.CancellationToken);

        var parameters = contract.Operation(new OperationKey("GET /a"))!.Specification.Request.Parameters;

        Assert.Equal(new ExampleValue("\"https://a.test/back?step=2\""), parameters.Schema("callback")!.Declared.Example);
        Assert.Equal(new ExampleValue("12"), parameters.Schema("size")!.Declared.Example);
    }

    [Fact]
    public async Task AReferenceWrittenInExampleDataIsDataNotARefusal()
    {
        var contract = await reader.ReadAsync(Contracts.Inline("""
            openapi: 3.1.0
            info: {title: t, version: '1'}
            paths:
              /x:
                get:
                  parameters:
                    - name: q
                      in: query
                      schema: {type: object, default: {$ref: 'http://127.0.0.1:9/default'}}
                      example: {$ref: 'http://127.0.0.1:9/parameter'}
                  responses:
                    '200':
                      description: ok
                      content:
                        application/json:
                          schema:
                            type: object
                            examples: [{$ref: 'http://127.0.0.1:9/listed'}]
                            properties:
                              link: {type: object, example: {$ref: '../link.json'}}
                          examples:
                            linked:
                              value: {$ref: 'http://127.0.0.1:9/value'}
            """), TestContext.Current.CancellationToken);

        Assert.Equal(["GET /x"], contract.OperationKeys().Select(key => key.Value));
    }

    [Fact]
    public async Task AnExplicitNullInAnEnumOrAnExampleIsJsonNull()
    {
        var status = await Property("3.0.3", "{type: string, nullable: true, enum: [NEW, PAID, null], example: null}");

        Assert.Equal(["\"NEW\"", "\"PAID\"", "null"], status.Enumeration.First(10).Select(value => value.Json));
        Assert.Equal(new ExampleValue("null"), status.Declared.Example);
    }

    [Fact]
    public async Task AnExplicitNullAsAParameterOrMediaExampleIsJsonNull()
    {
        var contract = await reader.ReadAsync(Contracts.Of("3.0.3", "  /orders:\n    get:\n      parameters:\n        - {name: q, in: query, schema: {type: string}, example: null}\n      responses:\n        \"200\":\n          description: ok\n          content:\n            application/json:\n              schema: {type: string}\n              example: null\n"), TestContext.Current.CancellationToken);
        var operation = contract.Operation(new OperationKey("GET /orders"))!.Specification;

        Assert.Equal(new ExampleValue("null"), operation.Request.Parameters.Schema("q")!.Declared.Example);
        Assert.Equal(new ExampleValue("null"), operation.Responses.Answering("200")!.Content()!.Body.Examples.First());
    }

    [Theory]
    [InlineData(5)]
    [InlineData(8)]
    public async Task AChainOfReferencesThatNeverCyclesIsMappedToItsDeepestRequiredProperty(int levels)
    {
        var schemas = string.Concat(Enumerable.Range(0, levels).Select(level => $"    L{level}: {{type: object, required: [name], properties: {{name: {{type: string}}, next: {{$ref: '#/components/schemas/L{level + 1}'}}}}}}\n"))
            + $"    L{levels}: {{type: object, required: [name], properties: {{name: {{type: string}}}}}}\n";
        var contract = await reader.ReadAsync(Contracts.Inline($"openapi: 3.0.3\ninfo: {{title: t, version: '1'}}\npaths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema: {{$ref: '#/components/schemas/L0'}}\ncomponents:\n  schemas:\n{schemas}"), TestContext.Current.CancellationToken);

        var schema = contract.Operation(new OperationKey("GET /a"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!;
        for (var level = 0; level < levels; level++)
        {
            Assert.Equal(["name"], schema.Structure.Members.Properties.Required());
            schema = schema.Structure.Members.Properties.Schema("next")!;
        }

        Assert.Equal(["name"], schema.Structure.Members.Properties.Required());
        Assert.Equal(["name"], schema.Structure.Members.Properties.Names());
    }

    [Fact]
    public async Task ANonAsciiExampleKeepsItsCharacters()
    {
        var text = await Property("3.0.3", "{type: string, example: \"crème brûlée <3\"}");

        Assert.Equal(new ExampleValue("\"crème brûlée <3\""), text.Declared.Example);
    }

    [Theory]
    [InlineData("swagger: '2.0'\ninfo: {title: t, version: '1'}\npaths: {}\n")]
    [InlineData("asyncapi: 2.6.0\ninfo: {title: t, version: '1'}\nchannels: {}\n")]
    [InlineData("openapi: 4.0.0\ninfo: {title: t, version: '1'}\npaths: {}\n")]
    [InlineData("just some text")]
    [InlineData(": : not yaml [")]
    [InlineData("")]
    [InlineData("- a\n- b\n")]
    [InlineData("openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths: {}\n---\nopenapi: 3.0.3\n")]
    [InlineData("openapi: 3.0.3\ninfo: {title: t, version: '1'}\ninfo: {title: u, version: '2'}\npaths: {}\n")]
    [InlineData("openapi: 3.0.3\npaths: {/a: {get: {responses: {'200': {description: ok}}}}}\n")]
    public async Task ADocumentThatIsNoOpenApi3ContractIsNotSupported(string content)
    {
        var refused = await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await reader.ReadAsync(Contracts.Inline(content), TestContext.Current.CancellationToken));

        Assert.Equal("api.yaml", refused.DocumentName);
    }

    [Fact]
    public async Task AContractWithoutOperationIsRefusedByTheDomain()
    {
        await Assert.ThrowsAsync<ContractWithoutOperationException>(async () => await reader.ReadAsync(Contracts.Inline("openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths: {}\n"), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("3.0.3", "{type: object}", false)]
    [InlineData("3.0.3", "{type: object, additionalProperties: false}", true)]
    [InlineData("3.0.3", "{type: object, additionalProperties: true}", false)]
    [InlineData("3.0.3", "{type: object, properties: {a: {type: string}}}", true)]
    [InlineData("3.0.3", "{type: object, properties: {a: {type: string}}, additionalProperties: false}", true)]
    [InlineData("3.0.3", "{type: object, properties: {a: {type: string}}, additionalProperties: true}", false)]
    [InlineData("3.0.3", "{type: object, properties: {a: {type: string}}, \"additionalProperties\": True}", false)]
    [InlineData("3.0.3", "{type: object, properties: {a: {type: string}}, additionalProperties: {type: string}}", false)]
    [InlineData("3.1.0", "{type: object, additionalProperties: false}", true)]
    [InlineData("3.1.0", "{type: object, properties: {a: {type: string}}, additionalProperties: true}", false)]
    [InlineData("3.1.0", "{type: object, properties: {a: {type: string}}}", true)]
    public async Task AnObjectIsClosedToTheMembersItDoesNotDeclareAsItsAdditionalPropertiesSays(string version, string schema, bool closed) =>
        Assert.Equal(closed, (await Property(version, schema)).Structure.Members.Properties.Closed());

    [Fact]
    public async Task AdditionalPropertiesIsReadThroughAReferenceAndAnAllOfAndNeverInExampleData()
    {
        var contract = await reader.ReadAsync(Contracts.Inline("""
            openapi: 3.0.3
            info: {title: Order API, version: "1.3"}
            paths:
              /orders:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema:
                          type: object
                          properties:
                            closed: {$ref: '#/components/schemas/Closed'}
                            open:
                              allOf:
                                - $ref: '#/components/schemas/Base'
                                - {additionalProperties: true}
                            properties: {type: object, properties: {additionalProperties: {type: boolean}}}
                          example: {properties: {additionalProperties: true}}
                  responses:
                    "201": {description: created}
            components:
              schemas:
                Closed: {type: object, additionalProperties: false}
                Base: {type: object, properties: {id: {type: string}}}
            """), TestContext.Current.CancellationToken);

        var order = contract.Operation(new OperationKey("POST /orders"))!.Specification.Request.Body!;
        var properties = order.Structure.Members.Properties;

        Assert.True(properties.Schema("closed")!.Structure.Members.Properties.Closed());
        Assert.False(properties.Schema("open")!.Structure.Members.Properties.Closed());
        Assert.Equal(["id"], properties.Schema("open")!.Structure.Members.Properties.Names());
        Assert.Equal("boolean", properties.Schema("properties")!.Structure.Members.Properties.Schema("additionalProperties")!.Type.Name);
        Assert.Equal(new ExampleValue("{\"properties\":{\"additionalProperties\":true}}"), order.Declared.Example);
    }

    private async Task<SchemaSpecification> Property(string version, string schema) =>
        (await reader.ReadAsync(Contracts.Of(version, $"  /orders:\n    get:\n      responses:\n        \"200\":\n          description: found\n          content:\n            application/json:\n              schema:\n                type: object\n                properties:\n                  field: {schema}\n"), TestContext.Current.CancellationToken))
            .Operation(new OperationKey("GET /orders"))!.Specification.Responses.Answering("200")!.Content()!.Body.Schema!
            .Structure.Members.Properties.Schema("field")!;

    // A value left empty in YAML is null (#1071); quoted, it is an empty text.
    [Theory]
    [InlineData("{note: }", "{\"note\":null}")]
    [InlineData("{note: null}", "{\"note\":null}")]
    [InlineData("{note: [~]}", "{\"note\":[null]}")]
    [InlineData("{note: \"\"}", "{\"note\":\"\"}")]
    public async Task A_value_left_empty_in_an_example_is_null(string example, string read)
    {
        var schema = await Property("3.1.0", "{type: object, example: " + example + "}");

        Assert.Equal(new ExampleValue(read), schema.Declared.Example);
    }

    [Fact]
    public void Only_the_values_of_the_data_are_written_null()
    {
        const string Empties = """
            openapi: 3.1.0
            info: {title: Shop, version: "1.0", description: , x-note: {example: }}
            paths:
              /orders:
                get:
                  responses:
                    "200":
                      description:
                      content:
                        application/json:
                          schema: {type: object, properties: {example: {description: }, status: {default: }}}
                          example: {"": 1, note: , text: ""}
            """;

        var guarded = ContractGuard.Guarded(new ContractDocument("api.yaml", Empties));

        var written = Foundry.Infrastructure.Checks.YamlDocument.Read(guarded).Tree!;
        var media = written["paths"]!["/orders"]!["get"]!["responses"]!["200"]!["content"]!["application/json"]!;
        Assert.Equal("""{"":1,"note":null,"text":""}""", media["example"]!.ToJsonString());
        Assert.Equal(2, guarded.Split("null").Length - 1);
    }
}
