using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// The contract and the examples of a mock (FR-604, FR-602, NFR-07), from contracts that try to tell a partner what it may not
/// read: whatever the contract says outside of the shape of the operations shown is not copied, a masked field is nowhere, its
/// schema shared or not, and what cannot be looked at whole gives no mock.
/// </summary>
public sealed class PartnerMockContractsTest
{
    private const string Head = "openapi: 3.0.3\ninfo: {title: acme-payments, version: 2.3.0, description: secret-prose, x-owner: secret-team, contact: {email: secret@acme.example}}\n"
        + "servers: [{url: https://secret.acme.example}]\ntags: [{name: secret-tag}]\nsecurity: [{secretScheme: []}]\n";

    private const string Payment = Head + """
        paths:
          /payments/{id}:
            description: secret-prose
            parameters: [{name: id, in: path, description: secret-prose, schema: {type: string, example: secret-example}}]
            get:
              operationId: payments.get
              summary: secret-prose
              tags: [secret-tag]
              externalDocs: {url: https://secret.acme.example}
              callbacks: {secret: {}}
              x-team: secret-team
              parameters: [{name: X-Trace, in: header, schema: {type: string}}]
              responses:
                "200":
                  description: secret-prose
                  headers: {X-Secret: {schema: {type: string}}}
                  links: {secret: {operationId: secret.op}}
                  content:
                    application/json:
                      example: {id: secret-example}
                      schema: {$ref: "#/components/schemas/SecretNamedPayment"}
            delete:
              operationId: secret.delete
              responses: {"204": {description: gone}}
          /secret:
            get: {responses: {"200": {description: secret}}}
        components:
          schemas:
            SecretNamedPayment:
              type: object
              description: secret-prose
              default: {id: secret-example}
              required: [id, risk]
              properties:
                id: {type: string, example: secret-example, x-column: secret_table}
                risk: {type: integer}
                owner: {type: string, enum: [secret-team, other]}
                parent: {$ref: "#/components/schemas/SecretNamedPayment"}
                file: {$ref: "file:///etc/secret.yaml"}
                web: {$ref: "https://secret.acme.example/schema.json"}
        """;

    private static readonly OperationKey Get = new("GET /payments/{id}");

    [Fact]
    public void Nothing_but_the_shape_of_the_operations_shown_is_copied()
    {
        var files = Written(Payment, Domain.Catalogue.PartnerMasks.None)!;

        Assert.DoesNotContain("secret", files.Contract + files.Examples, StringComparison.OrdinalIgnoreCase);
        var contract = JsonNode.Parse(files.Contract)!;
        Assert.Equal(["/payments/{id}"], contract["paths"]!.AsObject().Select(path => path.Key));
        Assert.Equal(["get"], contract["paths"]!["/payments/{id}"]!.AsObject().Select(operation => operation.Key));
        Assert.Equal(["id", "X-Trace"], contract["paths"]!["/payments/{id}"]!["get"]!["parameters"]!.AsArray().Select(parameter => parameter!["name"]!.GetValue<string>()));
        Assert.Equal(["id", "risk", "owner", "parent", "file", "web"], contract["components"]!["schemas"]!["Schema_PaymentsGetResponse200"]!["properties"]!.AsObject().Select(property => property.Key));
        Assert.Equal((1, 1), (files.Counts.Operations, files.Counts.Examples));
    }

    [Fact]
    public void A_masked_field_is_in_no_schema_of_its_operation_nor_in_its_examples()
    {
        var files = Written(Payment, Hiding("risk"))!;

        Assert.DoesNotContain("risk", files.Contract + files.Examples, StringComparison.Ordinal);
        Assert.Contains("\"parent\"", files.Contract, StringComparison.Ordinal);
        Assert.Contains("pay_31Fz9c", files.Examples, StringComparison.Ordinal);
        Assert.Equal(1, files.Counts.Examples);
    }

    // The example answers more than the contract declares: a partner never reads what no contract describes.
    [Fact]
    public void A_field_an_example_answers_beside_the_contract_is_not_copied()
    {
        var files = Written(Payment, Domain.Catalogue.PartnerMasks.None, """{"id":"pay_31Fz9c","undeclared":1,"parent":{"id":"pay_1","deeper":2}}""")!;

        Assert.DoesNotContain("undeclared", files.Examples, StringComparison.Ordinal);
        Assert.DoesNotContain("deeper", files.Examples, StringComparison.Ordinal);
        Assert.Contains("pay_1", files.Examples, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"id":"written by secret-team"}""")]
    [InlineData("""{"id":"pay","parent":{"owner":"secret-team"}}""")]
    public void An_example_whose_text_tells_what_a_partner_may_not_read_is_withheld_whole(string body) =>
        Assert.Equal(0, Written(Payment, Domain.Catalogue.PartnerMasks.None, body)!.Counts.Examples);

    [Fact]
    public void An_example_whose_body_is_no_JSON_is_withheld_where_a_field_is_masked()
    {
        Assert.Equal(0, Written(Payment, Hiding("risk"), "<payment><risk>87</risk></payment>")!.Counts.Examples);
        Assert.Equal(1, Written(Payment.Replace("application/json", "application/xml", StringComparison.Ordinal), Domain.Catalogue.PartnerMasks.None, "<payment/>")!.Counts.Examples);
    }

    [Theory]
    [InlineData("")]
    [InlineData("openapi: 3.0.3")]
    [InlineData("swagger: '2.0'\npaths: {}")]
    [InlineData("openapi: 3.0.3\npaths: [")]
    [InlineData("openapi: 3.0.3\npaths:\n  /payments/{id}: {post: {responses: {}}}")]
    public void A_contract_that_cannot_be_read_or_does_not_hold_the_operations_shown_gives_no_mock(string contract) =>
        Assert.Null(Written(contract, Domain.Catalogue.PartnerMasks.None));

    // A schema that opens on many others, each on many others again, once written in place for a mask.
    [Fact]
    public void A_contract_that_would_grow_without_end_gives_no_mock()
    {
        var levels = Enumerable.Range(0, 12).Select(level => $"    L{level}: {{type: object, properties: {{"
            + string.Join(", ", Enumerable.Range(0, 10).Select(field => $"f{field}: {{$ref: '#/components/schemas/L{level + 1}'}}")) + "}}\n");
        var contract = "openapi: 3.0.3\ninfo: {title: a, version: '1'}\npaths:\n  /payments/{id}:\n    get:\n      responses:\n        '200': {description: ok, content: {application/json: {schema: {$ref: '#/components/schemas/L0'}}}}\n"
            + "components:\n  schemas:\n" + string.Concat(levels) + "    L12: {type: string}\n";

        Assert.Null(Written(contract, Hiding("risk")));
        Assert.NotNull(Written(contract, Domain.Catalogue.PartnerMasks.None));
    }

    // No page of the portal shows a media type nor a field of a response: the mock is the first place that would tell their names.
    [Fact]
    public void A_field_of_a_response_or_a_media_type_that_tells_an_internal_name_is_not_copied()
    {
        const string body = """{"id":"pay_31Fz9c","risk":87,"parent":{"id":"pay_1"}}""";
        var contract = Payment.Replace("risk", "secretRisk", StringComparison.Ordinal);
        var files = Written(contract.Replace("application/json", "application/vnd.secret-team+json", StringComparison.Ordinal), Domain.Catalogue.PartnerMasks.None, body.Replace("risk", "secretRisk", StringComparison.Ordinal))!;

        Assert.DoesNotContain("secret", files.Contract + files.Examples, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["application/json"], MediaTypes(files));
        Assert.Contains("pay_31Fz9c", files.Examples, StringComparison.Ordinal);
        Assert.Empty(MediaTypes(Written(contract.Replace("application/json", "application/vnd.secret-team", StringComparison.Ordinal), Domain.Catalogue.PartnerMasks.None, body)!));
    }

    [Theory]
    [InlineData("application/vnd.secret-team+json: {schema: {type: string}}, application/json: {schema: {type: integer}}")]
    [InlineData("application/json: {schema: {type: integer}}, application/vnd.secret-team+json: {schema: {type: string}}")]
    public void A_media_type_that_tells_a_name_never_takes_the_place_of_the_plain_one(string content)
    {
        var contract = "openapi: 3.0.3\npaths:\n  /payments/{id}: {get: {responses: {'200': {description: d, content: {" + content + "}}}}}";

        Assert.Contains("\"application/json\":{\"schema\":{\"type\":\"integer\"}}", Written(contract, Domain.Catalogue.PartnerMasks.None, "7")!.Contract, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("SCRIPT", "import groovy")]
    [InlineData("PROXY", "https://intranet.example")]
    [InlineData("QUERY_ARGS", "secret-team")]
    public void A_dispatcher_that_runs_or_calls_something_or_tells_a_name_is_not_copied(string dispatcher, string rules)
    {
        var contract = Payment.Replace("operationId: payments.get", $"x-microcks-operation: {{dispatcher: {dispatcher}, dispatcherRules: '{rules}'}}\n      operationId: payments.get", StringComparison.Ordinal);

        Assert.DoesNotContain("x-microcks-operation", Written(contract, Domain.Catalogue.PartnerMasks.None)!.Contract, StringComparison.Ordinal);
    }

    [Fact]
    public void The_same_source_is_written_the_same_and_another_example_changes_the_contract_that_holds_its_print()
    {
        var first = Written(Payment, Domain.Catalogue.PartnerMasks.None)!;

        Assert.Equal(first, Written(Payment, Domain.Catalogue.PartnerMasks.None));
        Assert.NotEqual(first.Contract, Written(Payment, Domain.Catalogue.PartnerMasks.None, """{"id":"pay_other"}""")!.Contract);
    }

    private static IEnumerable<string> MediaTypes(PartnerMockFiles files) =>
        (JsonNode.Parse(files.Contract)!["paths"]!["/payments/{id}"]!["get"]!["responses"]!["200"]!["content"]?.AsObject() ?? []).Select(media => media.Key);

    private static Domain.Catalogue.PartnerMasks Hiding(string field) => Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedField(Get, new FieldSpot("response 200", field)), null)]);

    private static PartnerMockFiles? Written(string contract, Domain.Catalogue.PartnerMasks masks, string body = """{"id":"pay_31Fz9c","risk":87}""") =>
        new YamlPartnerMockContracts().Written(new PartnerMockSource(PartnerMockName.Of(new ApiName("acme-payments"), new PartnerCompanyId("lumen-bank")), new ApiVersion("2.3.0"), contract,
            [new PartnerMockOperation(Get, masks, text => text.Contains("secret", StringComparison.OrdinalIgnoreCase),
                [new ImportedExampleRequest(Get.Value, "pay_31Fz9c", "GET", "/payments/pay_31Fz9c", string.Empty, new Dictionary<string, string>(), string.Empty) { Response = new ImportedExampleResponse("200", body) }])],
            text => text.Contains("secret", StringComparison.OrdinalIgnoreCase), WithheldTypeNames.Of(MaskedNames.In(MaskableContract.Of([]), Domain.Catalogue.PartnerMasks.None), InternalNames.Of(["secret"], []), [])));
}
