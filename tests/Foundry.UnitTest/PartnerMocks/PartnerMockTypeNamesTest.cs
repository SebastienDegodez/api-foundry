using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// The names of the schemas in the contract of a mock (FR-604, FR-602, NFR-07), which name the types of the client a partner
/// generates: their own, but those that cite a team, a repository or something masked, which take the name of their place.
/// </summary>
public sealed class PartnerMockTypeNamesTest
{
    private const string Contract = """
        openapi: 3.0.3
        info: {title: acme-payments, version: 2.3.0}
        paths:
          /refunds:
            post:
              operationId: refunds.create
              requestBody: {content: {application/json: {schema: {$ref: "#/components/schemas/RefundRequest"}}}}
              responses:
                "201": {description: d, content: {application/json: {schema: {$ref: "#/components/schemas/Refund"}}}}
          /payments:
            get:
              operationId: payments.list
              responses:
                "200": {description: d, content: {application/json: {schema: {$ref: "#/components/schemas/Payment"}}}}
          /audits:
            get:
              operationId: audits.list
              responses:
                "200": {description: d, content: {application/json: {schema: {$ref: "#/components/schemas/Audit"}}}}
        components:
          schemas:
            RefundRequest: {title: RefundRequest of ledger, type: object, properties: {amount: {type: integer}, auditId: {type: string}}}
            Refund:
              type: object
              discriminator: {propertyName: kind, mapping: {full: "#/components/schemas/LedgerEntry", part: LedgerPart}}
              properties:
                kind: {type: string}
                entry: {$ref: "#/components/schemas/LedgerEntry"}
            LedgerEntry:
              type: object
              properties:
                lines: {type: array, items: {$ref: "#/components/schemas/LedgerLine"}}
                parent: {$ref: "#/components/schemas/LedgerEntry"}
                others: {type: object, additionalProperties: {$ref: "#/components/schemas/LedgerLine2"}}
                payment: {$ref: "#/components/schemas/Payment"}
                note: {type: string}
            LedgerLine: {type: object, properties: {amount: {type: integer}}}
            LedgerLine2: {type: object, properties: {amount: {type: string}}}
            LedgerPart: {type: object}
            Payment: {type: object, properties: {id: {type: string}, riskScore: {type: integer}}}
            Audit: {type: object, properties: {id: {type: string}}}
        """;

    private const string Answer = """{"kind":"full","entry":{"note":"a","lines":[{"amount":1}],"parent":{"note":"b","payment":{"id":"pay_1"}},"others":{"x":{"amount":"2"}}}}""";

    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly OperationKey Payments = new("GET /payments");

    [Fact]
    public void A_schema_keeps_its_name() =>
        Assert.Equal(["LedgerEntry", "LedgerLine", "LedgerLine2", "Payment", "Refund", "RefundRequest"], TypesOf(Contract, Internal(), Refunds, Payments));

    // The place: the schema or the operation that uses it, then the fields down to it. A schema that holds itself is named once.
    [Fact]
    public void A_schema_whose_name_cites_an_internal_one_is_named_by_its_place_and_nothing_tells_its_name()
    {
        var files = Written(Contract, Internal("acme/ledger"), Refunds, Payments);

        Assert.Equal(["Payment", "Refund", "RefundRequest", "Schema_Refund_Entry", "Schema_Refund_EntryLinesItem", "Schema_Refund_EntryOthersValue"], TypesIn(files));
        Assert.DoesNotContain("ledger", files.Contract, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("#/components/schemas/Schema_Refund_Entry", Schemas(files)["Schema_Refund_Entry"]!["properties"]!["parent"]!["$ref"]!.GetValue<string>());
        Assert.All(ReferencesIn(files.Contract), type => Assert.Contains(type, TypesIn(files)));
    }

    [Fact]
    public void The_examples_and_the_operations_are_the_same_whatever_the_names_of_the_schemas()
    {
        var (named, hidden) = (Written(Contract, Internal(), Refunds), Written(Contract, Internal("acme/ledger"), Refunds));

        Assert.Contains("pay_1", named.Examples, StringComparison.Ordinal);
        Assert.Equal(named.Examples, hidden.Examples);
        Assert.Equal(Paths(named).ToJsonString(), Paths(hidden).ToJsonString());
    }

    // The same version, another operation masked or shown again, or another schema whose name is withheld: the client compiles as it did.
    [Fact]
    public void A_name_given_by_the_place_stays_when_another_operation_or_another_name_comes_or_goes()
    {
        var alone = TypesOf(Contract, Internal("acme/ledger"), Refunds);

        Assert.Equal(alone, TypesOf(Contract, Internal("acme/ledger"), Payments, Refunds));
        Assert.Equal(alone.Append("Schema_Refund_EntryPayment").Except(["Payment"]).Order(StringComparer.Ordinal), TypesOf(Contract, Internal("acme/ledger", "acme/payment"), Refunds));
        Assert.Equal(alone, TypesOf(Contract.Replace("schemas:\n", "schemas:\n    LedgerFirst: {type: object}\n", StringComparison.Ordinal), Internal("acme/ledger"), Refunds));
    }

    [Fact]
    public void A_schema_an_operation_uses_itself_is_named_by_the_operation_and_the_part_of_it()
    {
        Assert.Equal(["LedgerEntry", "LedgerLine", "LedgerLine2", "Payment", "Schema_RefundsCreateBody", "Schema_RefundsCreateResponse201"],
            TypesOf(Contract, Internal("acme/refund-request", "acme/refund"), Refunds));
        Assert.Contains("Schema_PostRefundsBody", TypesOf(Contract.Replace("operationId: refunds.create", "deprecated: false", StringComparison.Ordinal), Internal("acme/refund-request"), Refunds));
        var parameter = Contract.Replace("operationId: payments.list", "parameters: [{name: sort-by, in: query, schema: {$ref: '#/components/schemas/LedgerPart'}}, {name: page, in: query, schema: {$ref: '#/components/schemas/LedgerPart'}}]\n      operationId: payments.list", StringComparison.Ordinal);
        Assert.Equal(["Payment", "Schema_PaymentsListQueryPage", "Schema_PaymentsListQuerySortBy"], TypesOf(parameter, Internal("acme/ledger"), Payments));
    }

    // A field masked, in the words of its own mask; a schema only a masked operation uses, « Audit », unless a partner reads its letters in a field.
    [Fact]
    public void A_schema_whose_name_cites_something_masked_is_named_by_its_place()
    {
        var contract = Contract.Replace("LedgerEntry", "AuditTrail", StringComparison.Ordinal).Replace("LedgerLine2", "AuditId", StringComparison.Ordinal);

        Assert.Equal(["AuditId", "LedgerLine", "Payment", "Refund", "RefundRequest", "Schema_Refund_Entry"], TypesOf(contract, Internal(), Refunds));
        Assert.Contains("AuditTrail", TypesOf(contract, Internal(), Refunds, new OperationKey("GET /audits")));
        Assert.Contains("Schema_Refund_Entry", TypesIn(Written(Contract.Replace("LedgerEntry", "RiskScoreEntry", StringComparison.Ordinal), text => MaskedField.ToldBy(text), Refunds)));
    }

    // The type of the masked place is written in place, and it is read all the same: « Payment » is no name to withhold.
    [Fact]
    public void A_schema_written_in_place_for_a_mask_withholds_no_other_name()
    {
        var contract = Contract.Replace("LedgerLine2", "PaymentLine", StringComparison.Ordinal).Replace("payment: {$ref: \"#/components/schemas/Payment\"}", "paid: {type: string}", StringComparison.Ordinal);
        var masks = Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedField(Payments, new FieldSpot("response 200", "riskScore")), null)]);

        Assert.Equal(["LedgerEntry", "LedgerLine", "PaymentLine", "Refund", "RefundRequest"], TypesIn(Written(contract, Internal().ToldBy, masks, Refunds, Payments)));
    }

    [Fact]
    public void When_the_internal_names_cannot_be_read_no_name_is_kept() =>
        Assert.All(TypesIn(Written(Contract, InternalNames.Unreadable.ToldBy, Refunds)), type => Assert.StartsWith("Schema_", type, StringComparison.Ordinal));

    // Kiota writes « Schema_Refund_Entry » and « schemaRefundEntry » alike in Java; Microcks and Kiota take no other character in a name.
    [Theory]
    [InlineData("Schema_Refund_Entry")]
    [InlineData("schemaRefundEntry")]
    [InlineData("Paiement réglé")]
    [InlineData("Page«Refund»")]
    public void A_schema_named_as_a_place_or_as_no_component_may_be_is_named_by_its_place(string name) =>
        Assert.Equal(["LedgerEntry", "LedgerLine", "LedgerLine2", "Refund", "RefundRequest", "Schema_Refund_EntryPayment"],
            TypesOf(Contract.Replace("Payment: {type", $"\"{name}\": {{type", StringComparison.Ordinal).Replace("schemas/Payment\"", $"schemas/{name}\"", StringComparison.Ordinal), Internal(), Refunds).Select(type => type.Replace("Schema_LedgerEntry_Payment", "Schema_Refund_EntryPayment", StringComparison.Ordinal)));

    // The members of a « oneOf » are at the same place, and two fields may be written with the same letters.
    [Fact]
    public void Two_schemas_at_the_same_place_have_two_names()
    {
        var contract = Contract.Replace("entry: {$ref: \"#/components/schemas/LedgerEntry\"}", "entry: {oneOf: [{$ref: '#/components/schemas/LedgerLine'}, {$ref: '#/components/schemas/LedgerLine2'}, {$ref: '#/components/schemas/LedgerPart'}]}", StringComparison.Ordinal);
        var files = Written(contract, Internal("acme/ledger"), Refunds);

        Assert.Equal(["Refund", "RefundRequest", "Schema_Refund_Entry", "Schema_Refund_Entry_or2", "Schema_Refund_Entry_or3"], TypesIn(files));
        Assert.Equal(["integer", "string"], ((string[])["Schema_Refund_Entry", "Schema_Refund_Entry_or2"]).Select(type => Schemas(files)[type]!["properties"]!["amount"]!["type"]!.GetValue<string>()));
    }

    // Each name holds the fields down to its place: a chain without end would write names without end.
    [Fact]
    public void A_chain_of_withheld_names_deeper_than_what_is_written_in_place_gives_no_mock()
    {
        var chain = "openapi: 3.0.3\npaths:\n  /refunds: {post: {responses: {'201': {description: d, content: {application/json: {schema: {$ref: '#/components/schemas/Ledger0'}}}}}}}\ncomponents:\n  schemas:\n"
            + string.Concat(Enumerable.Range(0, 80).Select(link => $"    Ledger{link}: {{type: object, properties: {{next: {{$ref: '#/components/schemas/Ledger{link + 1}'}}}}}}\n")) + "    Ledger80: {type: object}\n";

        Assert.Null(Files(chain, Internal("acme/ledger").ToldBy, Domain.Catalogue.PartnerMasks.None, Refunds));
        Assert.Equal(81, TypesOf(chain, Internal(), Refunds).Count);
    }

    private static InternalNames MaskedField => InternalNames.Of(["riskScore"], []);

    private static InternalNames Internal(params string[] repositories) =>
        InternalNames.Of(repositories.SelectMany(name => InternalNames.NamesOf(new RepositoryName(Forge.GitHub, name))), []);

    private static IReadOnlyList<string> TypesOf(string contract, InternalNames internals, params OperationKey[] shown) => TypesIn(Written(contract, internals, shown));

    private static IReadOnlyList<string> TypesIn(PartnerMockFiles files) => [.. Schemas(files).Select(type => type.Key).Order(StringComparer.Ordinal)];

    private static JsonObject Schemas(PartnerMockFiles files) => JsonNode.Parse(files.Contract)!["components"]!["schemas"]!.AsObject();

    private static JsonNode Paths(PartnerMockFiles files) => JsonNode.Parse(files.Contract)!["paths"]!;

    private static IEnumerable<string> ReferencesIn(string contract) => contract.Split("#/components/schemas/").Skip(1).Select(reference => reference[..reference.IndexOf('"', StringComparison.Ordinal)]);

    private static PartnerMockFiles Written(string contract, InternalNames internals, params OperationKey[] shown) => Written(contract, internals.ToldBy, shown);

    private static PartnerMockFiles Written(string contract, Func<string, bool> tells, params OperationKey[] shown) => Written(contract, tells, Domain.Catalogue.PartnerMasks.None, shown);

    private static PartnerMockFiles Written(string contract, Func<string, bool> tells, Domain.Catalogue.PartnerMasks masks, params OperationKey[] shown) => Files(contract, tells, masks, shown)!;

    private static PartnerMockFiles? Files(string contract, Func<string, bool> tells, Domain.Catalogue.PartnerMasks masks, params OperationKey[] shown) =>
        new YamlPartnerMockContracts().Written(new PartnerMockSource(PartnerMockName.Of(new ApiName("acme-payments"), new PartnerCompanyId("lumen-bank")), new ApiVersion("2.3.0"), contract,
            [.. shown.Select(key => new PartnerMockOperation(key, masks, tells, key != Refunds ? [] :
                [new ImportedExampleRequest(key.Value, "nominal", "POST", "/refunds", string.Empty, new Dictionary<string, string>(), """{"amount":1}""") { Response = new ImportedExampleResponse("201", Answer) }]))],
            _ => false));
}
