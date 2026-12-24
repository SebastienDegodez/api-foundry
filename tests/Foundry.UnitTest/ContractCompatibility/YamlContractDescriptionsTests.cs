using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>
/// The operations of a contract as the page of an operation reads them (EP-001-S04, FR-103): the parameters of the path
/// item and of the operation, then the properties of the body, nested and in arrays, through local references and
/// <c>allOf</c>; the facts of the type and the rules of each field, never an example; a recursive schema read once and a
/// text too large refused.
/// </summary>
public sealed class YamlContractDescriptionsTests
{
    private const string Head = "openapi: 3.0.3\ninfo: {title: T, version: '1'}\n";

    private readonly YamlContractDescriptions descriptions = new();

    [Fact]
    public void Each_operation_is_named_by_its_verb_and_path_its_operation_id_and_its_first_tag_in_the_order_of_the_contract()
    {
        var described = descriptions.Operations(Head + """
            paths:
              x-internal: {get: {operationId: hidden}}
              /payments:
                post: {operationId: payments.create, tags: [paiements, cartes]}
                get: {}
              /health:
                parameters: []
                summary: health
                delete: {operationId: health.reset, tags: [7]}
            """);

        Assert.Equal(
            [("GET /payments", null, null), ("POST /payments", "payments.create", "paiements"), ("DELETE /health", "health.reset", "7")],
            described.Operations.Select(operation => (operation.Key, operation.Id, operation.Group)));
        Assert.Equal(["GET /payments", "payments.create", "health.reset"], described.Operations.Select(operation => operation.Name));
    }

    [Fact]
    public void The_responses_an_operation_declares_are_its_statuses_as_written_in_the_order_of_the_contract()
    {
        var described = descriptions.Operations(Head + """
            paths:
              /payments:
                get: {responses: {'200': {description: ok}, 4XX: {$ref: '#/components/responses/Refused'}, x-note: {}, default: {description: other}}}
                post: {}
            """);

        Assert.Equal(["200", "4XX", "default"], described.Operations[0].Responses);
        Assert.Empty(described.Operations[1].Responses);
    }

    [Fact]
    public void The_accesses_of_an_operation_are_its_own_else_those_of_the_contract_each_scheme_by_its_type()
    {
        var described = descriptions.Operations(Head + """
            security: [{}, {token: []}, {token: []}, {key: [], login: []}]
            paths:
              /payments:
                get: {}
                post: {security: []}
                put: {security: [{alias: [read]}, {cookie: []}, {query: []}, {openid: []}, {tls: []}, {basic: []}, {oauth2: []}]}
            components:
              securitySchemes:
                token: {type: oauth2}
                key: {type: apiKey, in: header, name: X-Api-Key}
                login: {type: http, scheme: bearer}
                alias: {$ref: '#/components/securitySchemes/login'}
                cookie: {type: apiKey, in: cookie, name: session}
                query: {type: apiKey, in: query, name: cle}
                openid: {type: openIdConnect}
                tls: {type: mutualTLS}
                basic: {type: http, scheme: basic}
            """);

        Assert.Equal(["oauth2", "apiKey header X-Api-Key + http bearer"], described.Operations[0].Security);
        Assert.Equal(
            ["http bearer", "apiKey cookie session", "apiKey query cle", "openIdConnect", "mutualTLS", "http basic", "undefined oauth2"],
            described.Operations.Single(operation => operation.Key.StartsWith("PUT", StringComparison.Ordinal)).Security);
        Assert.Empty(described.Operations.Single(operation => operation.Key.StartsWith("POST", StringComparison.Ordinal)).Security);
    }

    [Fact]
    public void The_parameters_of_the_path_item_come_first_one_of_the_operation_replacing_one_of_the_same_place_and_name()
    {
        var operation = Single(Head + """
            paths:
              /payments/{paymentId}:
                parameters:
                  - {name: paymentId, in: path, required: true, schema: {type: string}}
                  - {name: trace, in: header, schema: {type: string}}
                get:
                  parameters:
                    - {name: trace, in: header, required: true, schema: {type: string, format: uuid}}
                    - {name: limit, in: query, schema: {$ref: '#/components/schemas/Limit'}}
                    - {$ref: '#/components/parameters/Page'}
                    - {name: nowhere, schema: {type: string}}
                    - {in: query, schema: {type: string}}
            components:
              parameters:
                Page: {name: page, in: query, schema: {type: integer, minimum: 1}}
              schemas:
                Limit: {type: integer, minimum: 1, maximum: 500}
            """);

        Assert.Equal(
            [("paymentId", "path", "string", null, true), ("trace", "header", "string", "uuid", true), ("limit", "query", "integer", null, false), ("page", "query", "integer", null, false)],
            operation.Fields.Select(field => (field.Name, field.Place, field.Type.Kind, field.Type.Format, field.Required)));
        Assert.Equal(new DescribedBound("500", false), operation.Fields[2].Rules.Maximum);
    }

    [Fact]
    public void The_properties_of_the_body_are_named_by_their_path_those_of_the_items_of_an_array_with_brackets()
    {
        var operation = Single(Head + """
            paths:
              /orders:
                post:
                  requestBody: {$ref: '#/components/requestBodies/Order'}
            components:
              requestBodies:
                Order:
                  content:
                    application/json:
                      schema: {$ref: '#/components/schemas/Order'}
                    application/xml:
                      schema: {type: object, properties: {ignored: {type: string}}}
              schemas:
                Order:
                  type: object
                  required: [lines]
                  properties:
                    billing: {properties: {city: {type: string}}}
                    lines:
                      type: array
                      items: {$ref: '#/components/schemas/Line'}
                    tags: {items: {type: string}}
                Line:
                  required: [sku]
                  properties: {sku: {type: string}, quantity: {type: integer}}
            """);

        Assert.Equal(
            [("billing", "object", null, false), ("billing.city", "string", null, false), ("lines", "array", "object", true),
                ("lines[].sku", "string", null, true), ("lines[].quantity", "integer", null, false), ("tags", "array", "string", false)],
            operation.Fields.Select(field => (field.Name, field.Type.Kind, field.Type.Items, field.Required)));
        Assert.All(operation.Fields, field => Assert.Equal("body", field.Place));
    }

    [Fact]
    public void The_members_of_all_of_add_their_properties_their_required_names_and_their_facts()
    {
        var operation = Single(Head + """
            paths:
              /refunds:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema:
                          allOf:
                            - {$ref: '#/components/schemas/Base'}
                            - required: [amount]
                              properties:
                                amount: {allOf: [{$ref: '#/components/schemas/Cents'}]}
            components:
              schemas:
                Base:
                  required: [paymentId]
                  properties: {paymentId: {type: string}, amount: {type: string}}
                Cents: {type: integer, x-unit: centimes, minimum: 1}
            """);

        Assert.Equal(
            [("paymentId", "string", null, true), ("amount", "string", null, true)],
            operation.Fields.Select(field => (field.Name, field.Type.Kind, field.Type.Unit, field.Required)));
    }

    [Fact]
    public void A_property_declared_by_all_of_alone_takes_its_type_its_unit_and_its_rules_from_its_members()
    {
        var field = Single(Head + """
            paths:
              /refunds:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema:
                          properties:
                            amount: {allOf: [{$ref: '#/components/schemas/Cents'}], maximum: 99999999}
            components:
              schemas:
                Cents: {type: integer, x-unit: centimes, minimum: 1}
            """).Fields.Single();

        Assert.Equal(("integer", "centimes"), (field.Type.Kind, field.Type.Unit));
        Assert.Equal((new DescribedBound("1", false), new DescribedBound("99999999", false)), (field.Rules.Minimum, field.Rules.Maximum));
    }

    [Fact]
    public void The_rules_are_the_values_the_bounds_the_lengths_the_pattern_and_the_number_of_items_never_an_example()
    {
        var fields = Single(Head + """
            paths:
              /refunds:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema:
                          properties:
                            currency: {type: string, enum: [EUR, USD, GBP], example: EUR, default: EUR}
                            reason: {type: string, minLength: 2, maxLength: 140, pattern: '^[a-z ]+$'}
                            lines: {type: array, minItems: 1, maxItems: 10, items: {type: string}}
                            rate: {type: number, minimum: 0, exclusiveMinimum: true, maximum: 1, exclusiveMaximum: false}
            """).Fields;

        Assert.Equal(["EUR", "USD", "GBP"], fields[0].Rules.Values);
        Assert.Equal((2, 140, "^[a-z ]+$"), (fields[1].Rules.MinLength, fields[1].Rules.MaxLength, fields[1].Rules.Pattern));
        Assert.Equal((1, 10), (fields[2].Rules.MinItems, fields[2].Rules.MaxItems));
        Assert.Equal((new DescribedBound("0", true), new DescribedBound("1", false)), (fields[3].Rules.Minimum, fields[3].Rules.Maximum));
        var note = Single(Head + """
            paths:
              /refunds:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema: {properties: {note: {type: string, example: rembourser}}}
            """).Fields.Single().Rules;
        Assert.Empty(note.Values);
        Assert.Equal(new DescribedRules(note.Values, null, null, null, null, null, null, null), note);
    }

    [Fact]
    public void An_exclusive_bound_of_open_api_3_1_is_a_number_of_its_own()
    {
        var field = Single("openapi: 3.1.0\ninfo: {title: T, version: '1'}\n" + """
            paths:
              /refunds:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema: {properties: {rate: {type: [number, 'null'], exclusiveMinimum: 0, exclusiveMaximum: 1}}}
            """).Fields.Single();

        Assert.Equal("number", field.Type.Kind);
        Assert.Equal((new DescribedBound("0", true), new DescribedBound("1", true)), (field.Rules.Minimum, field.Rules.Maximum));
    }

    [Fact]
    public void A_field_whose_type_the_contract_does_not_give_or_names_in_another_file_has_none()
    {
        var fields = Single(Head + """
            paths:
              /refunds:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema:
                          properties:
                            anything: {description: free}
                            elsewhere: {$ref: 'common.yaml#/Money'}
                            missing: {$ref: '#/components/schemas/Missing'}
                            nothing: {type: ['null']}
            """).Fields;

        Assert.Equal(["anything", "elsewhere", "missing", "nothing"], fields.Select(field => field.Name));
        Assert.All(fields, field => Assert.Equal(new DescribedType(null, null, null, null), field.Type));
    }

    [Theory]
    [InlineData("{type: integer}", false)]
    [InlineData("{type: ['null', integer]}", false)]
    [InlineData("{$ref: '#/components/schemas/Id'}", false)]
    [InlineData("{type: [integer, string]}", true)]
    [InlineData("{allOf: [{$ref: '#/components/schemas/Id'}]}", true)]
    [InlineData("{type: integer, anyOf: [{minimum: 1}]}", true)]
    [InlineData("{type: integer, oneOf: [{minimum: 1}]}", true)]
    public void A_type_combined_from_several_schemas_or_types_says_so(string schema, bool combined)
    {
        var field = Single(Head + """
            paths:
              /payments/(id):
                get:
                  parameters:
                    - (name: id, in: path, required: true, schema: SCHEMA)
            components:
              schemas:
                Id: (type: integer)
            """.Replace('(', '{').Replace(')', '}').Replace("SCHEMA", schema, StringComparison.Ordinal)).Fields.Single();

        Assert.Equal(("integer", combined), (field.Type.Kind, field.Type.Combined));
    }

    [Fact]
    public void A_recursive_schema_is_read_once_the_field_that_refers_to_it_again_keeps_its_type_alone()
    {
        var fields = Single(Head + """
            paths:
              /nodes:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema: {$ref: '#/components/schemas/Node'}
            components:
              schemas:
                Node:
                  type: object
                  properties:
                    label: {type: string}
                    parent: {$ref: '#/components/schemas/Node'}
                    children: {type: array, items: {$ref: '#/components/schemas/Node'}}
                Loop: {$ref: '#/components/schemas/Loop'}
                Self: {allOf: [{$ref: '#/components/schemas/Self'}]}
            """).Fields;

        Assert.Equal([("label", "string"), ("parent", "object"), ("children", "array")], fields.Select(field => (field.Name, field.Type.Kind)));
    }

    [Fact]
    public void A_reference_that_loops_or_an_all_of_that_holds_itself_ends_without_a_type()
    {
        var fields = Single(Head + """
            paths:
              /loops:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema:
                          properties:
                            loop: {$ref: '#/components/schemas/Loop'}
                            self: {$ref: '#/components/schemas/Self'}
            components:
              schemas:
                Loop: {$ref: '#/components/schemas/Loop'}
                Self: {allOf: [{$ref: '#/components/schemas/Self'}]}
            """).Fields;

        Assert.Equal([("loop", null), ("self", null)], fields.Select(field => (field.Name, field.Type.Kind)));
    }

    [Fact]
    public void An_operation_without_parameters_nor_body_has_no_field_and_a_contract_without_paths_no_operation()
    {
        Assert.Empty(Single(Head + "paths:\n  /health:\n    get: {responses: {'200': {description: ok}}}\n").Fields);
        Assert.Empty(descriptions.Operations(Head + "components: {}\n").Operations);
    }

    [Fact]
    public void A_text_that_is_not_open_api_is_refused_as_unreadable()
    {
        Assert.Equal(ContractNotReadableReason.NotOpenApi,
            Assert.Throws<ContractNotReadableException>(() => descriptions.Operations("asyncapi: 3.0.0\n")).Reason);
    }

    [Fact]
    public void A_body_whose_fields_go_beyond_the_budget_of_its_text_is_refused_as_too_large()
    {
        // Each level names the next one twice: a short text whose fields double at each level.
        var levels = string.Concat(Enumerable.Range(0, 20).Select(level =>
            $"    L{level}: {{properties: {{a: {{$ref: '#/components/schemas/L{level + 1}'}}, b: {{$ref: '#/components/schemas/L{level + 1}'}}}}}}\n"));
        var contract = Head + """
            paths:
              /bomb:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema: {$ref: '#/components/schemas/L0'}
            components:
              schemas:

            """ + levels + "    L20: {type: string}\n";

        Assert.Equal(ContractNotReadableReason.TooLarge,
            Assert.Throws<ContractNotReadableException>(() => descriptions.Operations(contract)).Reason);
    }

    [Fact]
    public void A_body_nested_deeper_than_the_limit_is_refused_as_too_large()
    {
        // Each schema holds the next one: a chain of references nested deeper than any text the YAML reader accepts.
        var chain = string.Concat(Enumerable.Range(0, 70).Select(level => $"    N{level}: {{properties: {{a: {{$ref: '#/components/schemas/N{level + 1}'}}}}}}\n"));
        var contract = Head + """
            paths:
              /deep:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema: {$ref: '#/components/schemas/N0'}
            components:
              schemas:

            """ + chain + "    N70: {type: string}\n";

        Assert.Equal(ContractNotReadableReason.TooLarge,
            Assert.Throws<ContractNotReadableException>(() => descriptions.Operations(contract)).Reason);
    }

    [Fact]
    public void The_fields_of_each_response_are_at_the_place_of_its_status_apart_from_those_of_the_request()
    {
        var operation = Single(Head + """
            paths:
              /payments/{id}:
                get:
                  parameters: [{name: id, in: path, required: true, schema: {type: string}}]
                  responses:
                    '200':
                      content:
                        application/json: {schema: {$ref: '#/components/schemas/Payment'}}
                        application/xml: {schema: {properties: {ignored: {type: string}}}}
                    '204': {description: nothing}
                    x-note: {content: {application/json: {schema: {properties: {ignored: {type: string}}}}}}
                    default: {$ref: '#/components/responses/Refused'}
            components:
              responses:
                Refused: {content: {application/json: {schema: {properties: {code: {type: string}}}}}}
              schemas:
                Payment:
                  required: [score]
                  properties:
                    score: {type: number}
                    lines: {type: array, items: {properties: {sku: {type: string}}}}
                    parent: {$ref: '#/components/schemas/Payment'}
            """);

        Assert.Equal(["id"], operation.Fields.Select(field => field.Name));
        Assert.Equal(
            [("score", "response 200", true), ("lines", "response 200", false), ("lines[].sku", "response 200", false), ("parent", "response 200", false), ("code", "response default", false)],
            operation.ResponseFields.Select(field => (field.Name, field.Place, field.Required)));
    }

    [Fact]
    public void Responses_nested_too_deep_or_with_too_many_fields_have_none_and_never_refuse_the_contract()
    {
        var levels = string.Concat(Enumerable.Range(0, 20).Select(level =>
            $"    L{level}: {{properties: {{a: {{$ref: '#/components/schemas/L{level + 1}'}}, b: {{$ref: '#/components/schemas/L{level + 1}'}}}}}}\n"));
        var chain = string.Concat(Enumerable.Range(0, 70).Select(level => $"    N{level}: {{properties: {{a: {{$ref: '#/components/schemas/N{level + 1}'}}}}}}\n"));

        var described = descriptions.Operations(Head + """
            paths:
              /deep:
                get: {responses: {'200': {content: {application/json: {schema: {$ref: '#/components/schemas/N0'}}}}}}
              /small:
                get: {responses: {'200': {content: {application/json: {schema: {$ref: '#/components/schemas/N69'}}}}}}
              /wide:
                get: {responses: {'200': {content: {application/json: {schema: {$ref: '#/components/schemas/L0'}}}}}}
              /written:
                post: {requestBody: {content: {application/json: {schema: {$ref: '#/components/schemas/N69'}}}}}
            components:
              schemas:

            """ + levels + "    L20: {type: string}\n" + chain + "    N70: {type: string}\n");

        Assert.Equal([0, 1, 0, 0], described.Operations.Select(operation => operation.ResponseFields.Count));
        Assert.Equal("a", Assert.Single(described.Operations[3].Fields).Name);
    }

    private DescribedOperation Single(string contract) => Assert.Single(descriptions.Operations(contract).Operations);
}
