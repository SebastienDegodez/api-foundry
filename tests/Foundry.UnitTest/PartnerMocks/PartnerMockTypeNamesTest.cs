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
            RefundRequest: {title: RefundRequest of ledger, type: object, properties: {amount: {type: integer}, reference: {type: string}}}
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
                paid: {$ref: "#/components/schemas/Payment"}
                note: {type: string}
            LedgerLine: {type: object, properties: {amount: {type: integer}}}
            LedgerLine2: {type: object, properties: {amount: {type: string}}}
            LedgerPart: {type: object}
            Payment: {type: object, properties: {id: {type: string}, riskScore: {type: integer}}}
            Audit: {type: object, properties: {id: {type: string}}}
        """;

    private const string Answer = """{"kind":"full","entry":{"note":"a","lines":[{"amount":1}],"parent":{"note":"b","paid":{"id":"pay_1"}},"others":{"x":{"amount":"2"}}}}""";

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
        Assert.Equal(alone.Append("Schema_Refund_EntryPaid").Except(["Payment"]).Order(StringComparer.Ordinal), TypesOf(Contract, Internal("acme/ledger", "acme/payment"), Refunds));
        Assert.Equal(alone, TypesOf(Contract.Replace("schemas:\n", "schemas:\n    LedgerFirst: {type: object}\n", StringComparison.Ordinal), Internal("acme/ledger"), Refunds));
    }

    [Fact]
    public void A_schema_an_operation_uses_itself_is_named_by_the_operation_and_the_part_of_it()
    {
        var contract = Contract.Replace("RefundRequest", "LedgerRequest", StringComparison.Ordinal).Replace("schemas/Refund\"", "schemas/LedgerPart\"", StringComparison.Ordinal);

        Assert.Equal(["Schema_RefundsCreateBody", "Schema_RefundsCreateResponse201"], TypesOf(contract, Internal("acme/ledger"), Refunds));
        Assert.Equal(["Schema_PostRefundsBody", "Schema_PostRefundsResponse201"], TypesOf(contract.Replace("operationId: refunds.create", "deprecated: false", StringComparison.Ordinal), Internal("acme/ledger"), Refunds));
        Assert.Equal(["Schema_ReglementLireBody", "Schema_ReglementLireResponse201"], TypesOf(contract.Replace("refunds.create", "règlement.lire", StringComparison.Ordinal), Internal("acme/ledger"), Refunds));
        var parameter = Contract.Replace("operationId: payments.list", "parameters: [{name: sort-by, in: query, schema: {$ref: '#/components/schemas/LedgerPart'}}, {name: page, in: query, schema: {$ref: '#/components/schemas/LedgerPart'}}]\n      operationId: payments.list", StringComparison.Ordinal);
        Assert.Equal(["Payment", "Schema_PaymentsListQueryPage", "Schema_PaymentsListQuerySortBy"], TypesOf(parameter, Internal("acme/ledger"), Payments));
    }

    // Two operations whose « operationId » reads the same are named by their verb and path: masking the first does not give its names to the second.
    [Fact]
    public void Two_operations_that_read_alike_are_told_apart_whichever_is_masked()
    {
        var contract = Contract.Replace("schemas/Refund\"", "schemas/LedgerLine\"", StringComparison.Ordinal).Replace("schemas/Payment\"}}}}\n  /audits", "schemas/LedgerLine2\"}}}}\n  /audits", StringComparison.Ordinal).Replace("payments.list", "refunds_create", StringComparison.Ordinal);

        Assert.Equal(["RefundRequest", "Schema_GetPaymentsResponse200", "Schema_PostRefundsResponse201"], TypesOf(contract, Internal("acme/ledger"), Refunds, Payments));
        Assert.Equal(["Schema_GetPaymentsResponse200"], TypesOf(contract, Internal("acme/ledger"), Payments));
    }

    // Written once for the schema that holds it, under its first field.
    [Fact]
    public void Two_fields_of_one_schema_have_one_type()
    {
        var files = Written(Contract.Replace("kind: {type: string}", "first: {$ref: '#/components/schemas/LedgerEntry'}", StringComparison.Ordinal), Internal("acme/ledger"), Refunds);

        Assert.DoesNotContain("Schema_Refund_Entry", TypesIn(files));
        Assert.Equal(["#/components/schemas/Schema_Refund_First"], Schemas(files)["Refund"]!["properties"]!.AsObject().Select(field => field.Value!["$ref"]!.GetValue<string>()).Distinct());
    }

    // The contract of acme-orders of the repository: only orders.get gives an « Order », and the partner reads /orders.
    [Fact]
    public void Masking_the_only_operation_that_gives_a_schema_keeps_the_names_of_the_others()
    {
        var orders = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "client-migration", "acme-orders-2.4.1.yaml"));

        Assert.Equal(["OrderCreated", "OrderRequest"], TypesOf(orders, Internal("acme/orders"), new OperationKey("POST /orders")));
        Assert.Equal(["Cancellation", "Order", "OrderCreated", "OrderRequest"], TypesOf(orders, Internal("acme/orders"), new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}"), new OperationKey("DELETE /orders/{orderId}")));
    }

    // « Audit », that a masked operation alone gives and no partner reads; « PaymentReceipt » cites « Payment », which /payments/{id}/receipts tells.
    [Fact]
    public void A_schema_whose_name_cites_one_only_a_masked_operation_uses_is_named_by_its_place()
    {
        var contract = Contract.Replace("LedgerEntry", "AuditTrail", StringComparison.Ordinal);

        Assert.Equal(["LedgerLine", "LedgerLine2", "Payment", "Refund", "RefundRequest", "Schema_Refund_Entry"], TypesOf(contract, Internal(), Refunds));
        Assert.Contains("AuditTrail", TypesOf(contract, Internal(), Refunds, new OperationKey("GET /audits")));
        Assert.Contains("AuditTrail", TypesOf(contract.Replace("reference:", "auditId:", StringComparison.Ordinal), Internal(), Refunds));
        var receipts = Contract.Replace("paid: {$ref: \"#/components/schemas/Payment\"}", "paid: {type: string}", StringComparison.Ordinal).Replace("LedgerEntry", "PaymentReceipt", StringComparison.Ordinal);
        Assert.Contains("Schema_Refund_Entry", TypesOf(receipts, Internal(), Refunds));
        Assert.Contains("PaymentReceipt", TypesOf(receipts.Replace("/refunds:", "/payments/{id}/receipts:", StringComparison.Ordinal), Internal(), new OperationKey("POST /payments/{id}/receipts")));
    }

    // Used by nothing, or named by a mapping alone: nobody masked it.
    [Fact]
    public void A_schema_no_operation_uses_withholds_no_name() =>
        Assert.Equal(["LedgerEntry", "LedgerLine", "LedgerLine2", "Payment", "Refund", "RefundRequest"],
            TypesOf(Contract.Replace("schemas:\n", "schemas:\n    Request: {type: object}\n    Entry: {type: object}\n", StringComparison.Ordinal).Replace("part: LedgerPart", "part: Line", StringComparison.Ordinal).Replace("LedgerPart:", "Line:", StringComparison.Ordinal), Internal(), Refunds));

    [Fact]
    public void A_schema_whose_name_cites_a_masked_field_or_the_schema_of_one_is_named_by_its_place()
    {
        var contract = Contract.Replace("riskScore: {type: integer}", "riskScore: {$ref: '#/components/schemas/Exposure'}", StringComparison.Ordinal).Replace("schemas:\n", "schemas:\n    Exposure: {type: integer}\n", StringComparison.Ordinal)
            .Replace("LedgerLine2", "ExposureLine", StringComparison.Ordinal).Replace("LedgerLine", "RiskScoreLine", StringComparison.Ordinal).Replace("paid: {$ref: \"#/components/schemas/Payment\"}", "paid: {type: string}", StringComparison.Ordinal);
        var masks = Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedField(Payments, new FieldSpot("response 200", "riskScore")), null)]);
        var masked = MaskedNames.In(MaskableContract.Of([]), masks);

        Assert.Equal(["LedgerEntry", "Refund", "RefundRequest", "Schema_LedgerEntry_LinesItem", "Schema_LedgerEntry_OthersValue"], TypesIn(Files(contract, masked, Internal(), masks, Refunds, Payments)!));
    }

    // Declared under the operation or under its path, a parameter of a masked operation is masked with it.
    [Theory]
    [InlineData("  /audits:\n    get:\n", "  /audits:\n    parameters: [{name: x, in: query, schema: {$ref: '#/components/schemas/Exposure'}}]\n    get:\n")]
    [InlineData("  /audits:\n    get:\n", "  /audits:\n    get:\n      parameters: [{name: x, in: query, schema: {$ref: '#/components/schemas/Exposure'}}]\n")]
    public void A_schema_only_a_parameter_of_a_masked_operation_uses_withholds_the_names_that_cite_it(string former, string with)
    {
        var contract = WithExposure.Replace(former, with, StringComparison.Ordinal);

        Assert.Contains("Schema_Refund_Entry", TypesOf(contract, Internal(), Refunds));
        Assert.Contains("ExposureEntry", TypesOf(contract, Internal(), Refunds, new OperationKey("GET /audits")));
    }

    [Fact]
    public void A_schema_only_a_masked_parameter_uses_withholds_the_names_that_cite_it()
    {
        var contract = WithExposure.Replace("operationId: payments.list", "parameters: [{name: x, in: query, schema: {$ref: '#/components/schemas/Exposure'}}]\n      operationId: payments.list", StringComparison.Ordinal);
        var masks = Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedField(Payments, new FieldSpot("query", "x")), null)]);

        Assert.Contains("ExposureEntry", TypesOf(contract, Internal(), Refunds, Payments));
        Assert.Contains("Schema_Refund_Entry", TypesIn(Files(contract, Nothing, Internal(), masks, Refunds, Payments)!));
    }

    // « ledgerRisk » names a repository: the field is not served, and the schema it alone uses is not known to the partner.
    [Fact]
    public void A_schema_only_a_field_named_after_an_internal_name_uses_withholds_the_names_that_cite_it() =>
        Assert.Contains("Schema_Refund_Entry", TypesOf(WithExposure.Replace("reference: {type: string}", "ledgerRisk: {$ref: '#/components/schemas/Exposure'}", StringComparison.Ordinal), Internal("acme/ledger"), Refunds));

    // The type of the masked place is written in place, and it is read all the same: « Payment » is no name to withhold.
    [Fact]
    public void A_schema_written_in_place_for_a_mask_withholds_no_other_name()
    {
        var contract = Contract.Replace("LedgerLine2", "PaymentLine", StringComparison.Ordinal).Replace("paid: {$ref: \"#/components/schemas/Payment\"}", "paid: {type: string}", StringComparison.Ordinal);
        var masks = Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedField(Payments, new FieldSpot("response 200", "riskScore")), null)]);

        Assert.Equal(["LedgerEntry", "LedgerLine", "PaymentLine", "Refund", "RefundRequest"], TypesIn(Files(contract, Nothing, Internal(), masks, Refunds, Payments)!));
    }

    [Fact]
    public void When_the_internal_names_cannot_be_read_no_name_is_kept() =>
        Assert.All(TypesIn(Written(Contract, InternalNames.Unreadable, Refunds)), type => Assert.StartsWith("Schema_", type, StringComparison.Ordinal));

    // Kiota writes « Schema_Refund_Entry » and « schemaRefundEntry » alike in Java; Microcks and Kiota take no other character in a name.
    [Theory]
    [InlineData("Schema_Refund_Entry")]
    [InlineData("schemaRefundEntry")]
    [InlineData("Paiement réglé")]
    [InlineData("Page«Refund»")]
    public void A_schema_named_as_a_place_or_as_no_component_may_be_is_named_by_its_place(string name) =>
        Assert.Equal(["LedgerEntry", "LedgerLine", "LedgerLine2", "Refund", "RefundRequest", "Schema_LedgerEntry_Paid"],
            TypesOf(Contract.Replace("Payment: {type", $"\"{name}\": {{type", StringComparison.Ordinal).Replace("schemas/Payment\"", $"schemas/{name}\"", StringComparison.Ordinal), Internal(), Refunds));

    // Kiota writes the four in two files, « Refund » and « LedgerLine », and loses two of them.
    [Fact]
    public void Schemas_whose_names_a_generator_reads_alike_are_named_by_their_place()
    {
        var contract = Contract.Replace("LedgerLine2", "ledger-line", StringComparison.Ordinal).Replace("Payment: {type", "refund: {type", StringComparison.Ordinal).Replace("schemas/Payment\"", "schemas/refund\"", StringComparison.Ordinal);

        Assert.Equal(["LedgerEntry", "RefundRequest", "Schema_LedgerEntry_LinesItem", "Schema_LedgerEntry_OthersValue", "Schema_LedgerEntry_Paid", "Schema_RefundsCreateResponse201"], TypesOf(contract, Internal(), Refunds));
    }

    // The members of a « oneOf » are at the same place, and two fields may be written with the same letters.
    [Fact]
    public void Two_schemas_at_the_same_place_have_two_names()
    {
        var contract = Contract.Replace("entry: {$ref: \"#/components/schemas/LedgerEntry\"}", "entry: {oneOf: [{$ref: '#/components/schemas/LedgerLine'}, {$ref: '#/components/schemas/LedgerLine2'}, {$ref: '#/components/schemas/LedgerPart'}]}\n        entryOr2: {$ref: '#/components/schemas/LedgerOther'}", StringComparison.Ordinal).Replace("schemas:\n", "schemas:\n    LedgerOther: {type: object}\n", StringComparison.Ordinal);
        var files = Written(contract, Internal("acme/ledger"), Refunds);

        Assert.Equal(["Refund", "RefundRequest", "Schema_Refund_Entry", "Schema_Refund_EntryOr2_or2", "Schema_Refund_Entry_or2", "Schema_Refund_Entry_or3"], TypesIn(files));
        Assert.Equal(["integer", "string"], ((string[])["Schema_Refund_Entry", "Schema_Refund_Entry_or2"]).Select(type => Schemas(files)[type]!["properties"]!["amount"]!["type"]!.GetValue<string>()));
    }

    // Written for each place, the twenty schemas would be four hundred, and the contract nineteen times as long: each is written once, under its first place.
    [Theory]
    [InlineData(20)]
    [InlineData(100)]
    public void A_contract_that_its_withheld_schemas_would_swell_writes_each_once(int count)
    {
        var contract = Linked(count);
        var files = Written(contract, Internal("acme/ledger"), [.. Enumerable.Range(0, count).Select(rank => new OperationKey($"GET /o{rank}"))]);

        Assert.Equal(count, Schemas(files).Count);
        Assert.InRange(files.Contract.Length, 1, contract.Length * 3);
        Assert.Contains("Schema_O0Response200", TypesIn(files));
        Assert.All(ReferencesIn(files.Contract), type => Assert.Contains(type, Schemas(files)));
        Assert.DoesNotContain("ledger", files.Contract, StringComparison.OrdinalIgnoreCase);
    }

    // The error of every answer, and three schemas that hold one another: what the operations of an ordinary contract share.
    [Fact]
    public void A_contract_whose_operations_share_a_few_withheld_schemas_names_them_by_operation()
    {
        var operations = Enumerable.Range(0, 20).Select(rank => new OperationKey($"GET /o{rank}")).ToArray();
        var answers = string.Concat(((string[])["400", "404", "409", "500"]).Select(status => $", '{status}': {{description: d, content: {{application/json: {{schema: {{$ref: '#/components/schemas/LedgerProblem'}}}}}}}}"));
        var contract = "openapi: 3.0.3\npaths:\n"
            + string.Concat(operations.Select((_, rank) => $"  /o{rank}: {{get: {{operationId: o{rank}, responses: {{'200': {{description: d, content: {{application/json: {{schema: {{$ref: '#/components/schemas/LedgerEntry'}}}}}}}}{answers}}}}}}}\n"))
            + "components:\n  schemas:\n"
            + $"    LedgerProblem: {{type: object, properties: {{{Fields(6)}}}}}\n    LedgerEntry: {{type: object, properties: {{line: {{$ref: '#/components/schemas/LedgerLine'}}, {Fields(8)}}}}}\n"
            + $"    LedgerLine: {{type: object, properties: {{amount: {{$ref: '#/components/schemas/LedgerAmount'}}, {Fields(8)}}}}}\n    LedgerAmount: {{type: object, properties: {{{Fields(2)}}}}}\n";

        var all = TypesOf(contract, Internal("acme/ledger"), operations);
        Assert.Equal(20 * 7, all.Count);
        Assert.Equal(all.Where(type => !type.StartsWith("Schema_O0Response", StringComparison.Ordinal)), TypesOf(contract, Internal("acme/ledger"), operations[1..]));
    }

    // Deeper than what is written in place may be, and shared by two operations: masking the first renames nothing of the second.
    [Fact]
    public void A_long_chain_of_withheld_schemas_is_named_by_operation_too()
    {
        const int Links = 80;
        var contract = "openapi: 3.0.3\npaths:\n"
            + string.Concat(((string[])["a", "b"]).Select(name => $"  /{name}: {{get: {{operationId: {name}.get, responses: {{'200': {{description: d, content: {{application/json: {{schema: {{$ref: '#/components/schemas/Ledger0'}}}}}}}}}}}}}}\n"))
            + "components:\n  schemas:\n"
            + string.Concat(Enumerable.Range(0, Links).Select(link => $"    Ledger{link}: {{type: object, properties: {{next: {{$ref: '#/components/schemas/Ledger{(link + 1) % Links}'}}, {Fields(20)}}}}}\n"));
        var (a, b) = (new OperationKey("GET /a"), new OperationKey("GET /b"));

        var (both, second) = (TypesOf(contract, Internal("acme/ledger"), a, b), TypesOf(contract, Internal("acme/ledger"), b));
        Assert.Equal((2 * Links, Links), (both.Count, second.Count));
        Assert.Empty(second.Except(both));
    }

    // Both names are longer than a name may be, and start alike: masking the first operation does not give its name to the second.
    [Fact]
    public void Two_places_whose_names_are_cut_stay_apart_whichever_is_masked()
    {
        const string Long = "/organizations/{organizationId}/accounts/{accountId}/beneficiaries/{beneficiaryId}/authorizations/{authorizationId}";
        var contract = Contract.Replace("operationId: refunds.create", "deprecated: false", StringComparison.Ordinal).Replace("operationId: payments.list", "deprecated: false", StringComparison.Ordinal)
            .Replace("  /refunds:\n    post:", $"  {Long}/limits:\n    get:", StringComparison.Ordinal).Replace("/payments:", Long + "/holders:", StringComparison.Ordinal)
            .Replace("schemas/Refund\"", "schemas/LedgerLine\"", StringComparison.Ordinal).Replace("schemas/Payment\"}}}}\n  /audits", "schemas/LedgerLine2\"}}}}\n  /audits", StringComparison.Ordinal);
        var (limits, holders) = (new OperationKey($"GET {Long}/limits"), new OperationKey($"GET {Long}/holders"));

        var alone = Assert.Single(TypesOf(contract, Internal("acme/ledger"), holders));
        var both = TypesOf(contract, Internal("acme/ledger"), limits, holders).Where(type => type.StartsWith("Schema_", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, both.Count);
        Assert.Contains(alone, both);
        Assert.EndsWith("HoldersResponse200", alone, StringComparison.Ordinal);
        Assert.InRange(alone.Length, 1, 100);
    }

    // Each name holds the fields down to its place: a long one is cut.
    [Fact]
    public void A_chain_of_withheld_names_deeper_than_what_is_written_in_place_is_written_with_names_of_a_bounded_length()
    {
        var chain = "openapi: 3.0.3\npaths:\n  /refunds: {post: {responses: {'201': {description: d, content: {application/json: {schema: {$ref: '#/components/schemas/Ledger0'}}}}}}}\ncomponents:\n  schemas:\n"
            + string.Concat(Enumerable.Range(0, 80).Select(link => $"    Ledger{link}: {{type: object, properties: {{next: {{$ref: '#/components/schemas/Ledger{link + 1}'}}}}}}\n")) + "    Ledger80: {type: object}\n";
        var types = TypesOf(chain, Internal("acme/ledger"), Refunds);

        Assert.Equal(81, types.Count);
        Assert.All(types, type => Assert.InRange(type.Length, 1, 106));
        Assert.Equal(81, TypesOf(chain, Internal(), Refunds).Count);
    }

    /// <summary>The contract with an « Exposure » no operation uses, and an entry whose name cites it.</summary>
    private static string WithExposure => Contract.Replace("LedgerEntry", "ExposureEntry", StringComparison.Ordinal).Replace("schemas:\n", "schemas:\n    Exposure: {type: integer}\n", StringComparison.Ordinal);

    /// <summary>As many operations as schemas, each of which leads to all the others.</summary>
    private static string Linked(int count) => "openapi: 3.0.3\npaths:\n"
        + string.Concat(Enumerable.Range(0, count).Select(rank => $"  /o{rank}: {{get: {{operationId: o{rank}, responses: {{'200': {{description: d, content: {{application/json: {{schema: {{$ref: '#/components/schemas/Ledger{rank}'}}}}}}}}}}}}}}\n"))
        + "components:\n  schemas:\n"
        + string.Concat(Enumerable.Range(0, count).Select(rank => $"    Ledger{rank}: {{type: object, properties: {{next: {{$ref: '#/components/schemas/Ledger{(rank + 1) % count}'}}, far: {{$ref: '#/components/schemas/Ledger{(rank * 7) % count}'}}, {Fields(8)}}}}}\n"));

    private static string Fields(int count) => string.Join(", ", Enumerable.Range(0, count).Select(field => $"f{field}: {{type: string}}"));

    private static MaskedNames Nothing => MaskedNames.In(MaskableContract.Of([]), Domain.Catalogue.PartnerMasks.None);

    private static InternalNames Internal(params string[] repositories) =>
        InternalNames.Of(repositories.SelectMany(name => InternalNames.NamesOf(new RepositoryName(Forge.GitHub, name))), []);

    private static IReadOnlyList<string> TypesOf(string contract, InternalNames internals, params OperationKey[] shown) => TypesIn(Written(contract, internals, shown));

    private static IReadOnlyList<string> TypesIn(PartnerMockFiles files) => [.. Schemas(files).Select(type => type.Key).Order(StringComparer.Ordinal)];

    private static JsonObject Schemas(PartnerMockFiles files) => JsonNode.Parse(files.Contract)!["components"]!["schemas"]!.AsObject();

    private static JsonNode Paths(PartnerMockFiles files) => JsonNode.Parse(files.Contract)!["paths"]!;

    private static IEnumerable<string> ReferencesIn(string contract) => contract.Split("#/components/schemas/").Skip(1).Select(reference => reference[..reference.IndexOf('"', StringComparison.Ordinal)]);

    private static PartnerMockFiles Written(string contract, InternalNames internals, params OperationKey[] shown) => Files(contract, Nothing, internals, Domain.Catalogue.PartnerMasks.None, shown)!;

    /// <summary>The files, the names the partner reads being those of the paths shown, as the pages list them.</summary>
    private static PartnerMockFiles? Files(string contract, MaskedNames masked, InternalNames internals, Domain.Catalogue.PartnerMasks masks, params OperationKey[] shown) =>
        new YamlPartnerMockContracts().Written(new PartnerMockSource(PartnerMockName.Of(new ApiName("acme-payments"), new PartnerCompanyId("lumen-bank")), new ApiVersion("2.3.0"), contract,
            [.. shown.Select(key => new PartnerMockOperation(key, masks, text => masked.ToldBy(text) || internals.ToldBy(text), key != Refunds ? [] :
                [new ImportedExampleRequest(key.Value, "nominal", "POST", "/refunds", string.Empty, new Dictionary<string, string>(), """{"amount":1}""") { Response = new ImportedExampleResponse("201", Answer) }]))],
            internals.ToldBy, WithheldTypeNames.Of(masked, internals, shown.SelectMany(key => key.Value.Split(' ', '/')))));
}
