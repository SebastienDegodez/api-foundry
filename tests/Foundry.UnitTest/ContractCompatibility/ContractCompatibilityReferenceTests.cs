using Foundry.Application.ContractAudits.Published;
using System.Diagnostics;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>
/// The acceptance criteria of the compatibility (E1.14, E1.12) on the reference pairs of
/// <c>reference/order-api-1.3-compatibility/</c>, read by the real shape reader and classified by <c>diff.classifier
/// v1</c>: the same verdicts as contract-compatibility.feature.
/// </summary>
[Collection(TimingGroup.Name)] // A_contract_padded_with_text_is_still_refused_fast_as_too_large holds a time budget
public sealed class ContractCompatibilityReferenceTests
{
    private readonly YamlContractShapes shapes = new();

    // AC-01 — Changement cassant (FR-114, FR-112)
    [Fact]
    public void AC01_removing_an_enum_value_breaks_and_calls_for_a_major_version()
    {
        var report = Classify("paid-removed.yaml");

        Assert.Equal(["breaking", "2.0.0"], Verdict(report));
        Assert.Equal(
            [
                ["POST /orders", "201", "body.status", "enum-value", "PAID", "removed", "breaking"],
                ["GET /orders/{orderId}", "200", "body.status", "enum-value", "PAID", "removed", "breaking"],
            ],
            Rows(report));
    }

    // AC-02 — Changement compatible (FR-114)
    [Fact]
    public void AC02_a_request_field_made_optional_is_compatible()
    {
        var report = Classify("email-optional.yaml");

        Assert.Equal(["compatible", "1.4.0"], Verdict(report));
        Assert.Equal([["POST /orders", "request", "body.customer.email", "required", "", "removed", "compatible"]], Rows(report));
    }

    // AC-03 — Ajout en réponse risqué (FR-114)
    [Fact]
    public void AC03_an_enum_value_added_to_a_response_is_risky_for_clients()
    {
        var report = Classify("shipped-added.yaml");

        Assert.Equal(["risky", "1.4.0"], Verdict(report));
        Assert.Equal(
            [
                ["POST /orders", "201", "body.status", "enum-value", "SHIPPED", "added", "risky"],
                ["GET /orders/{orderId}", "200", "body.status", "enum-value", "SHIPPED", "added", "risky"],
            ],
            Rows(report));
    }

    [Fact]
    public void A_required_property_added_to_the_request_is_one_breaking_change() =>
        Assert.Equal([["POST /orders", "request", "body.customer.phone", "property", "", "added", "breaking"]], Rows(Classify("phone-required.yaml")));

    [Fact]
    public void A_removed_operation_is_one_breaking_change() =>
        Assert.Equal([["GET /orders/{orderId}", "", "", "operation", "", "removed", "breaking"]], Rows(Classify("read-removed.yaml")));

    [Fact]
    public void A_new_description_leaves_the_shape_unchanged()
    {
        var report = Classify("description-changed.yaml");

        Assert.Equal(["unchanged", "1.3.1"], Verdict(report));
        Assert.Empty(Rows(report));
    }

    // The correction of the audit: the reference named nothing and now resolves to an address, a shape its consumers
    // never saw; the 400 is new
    [Fact]
    public void The_correction_of_the_audit_resolves_a_reference_and_adds_a_response()
    {
        var report = CompatibilityClassifier.Classify(
            shapes.Shape(Read(ContractReferences.OrderApiCorrection, "openapi.yaml")),
            shapes.Shape(Read(ContractReferences.OrderApiCorrection, "openapi.corrected.yaml")));

        Assert.Equal(["risky", "1.4"], Verdict(report));
        Assert.Equal(
            [
                ["POST /orders", "request", "body.shippingAddress", "unresolved", "#/components/schemas/Adress", "removed", "risky"],
                ["POST /orders", "400", "", "response", "", "added", "risky"],
            ],
            Rows(report));
    }

    [Fact]
    public void A_reference_that_no_longer_names_anything_breaks_the_contract()
    {
        var report = CompatibilityClassifier.Classify(
            shapes.Shape(Read(ContractReferences.OrderApiCorrection, "openapi.corrected.yaml")),
            shapes.Shape(Read(ContractReferences.OrderApiCorrection, "openapi.yaml")));

        Assert.Equal("breaking", Verdict(report)[0]);
        Assert.Equal(
            ["POST /orders", "request", "body.shippingAddress", "unresolved", "#/components/schemas/Adress", "added", "breaking"],
            Rows(report)[^1]);
    }

    // The journey of foundry-app (ContractCompatibilityJourneyIT): the audit of Shipping API 1.3.0 corrects its shipping
    // address to a schema that requires a street and a city, so its clients that send another address break
    [Fact]
    public void The_shipping_reference_corrected_to_an_address_that_requires_a_street_and_a_city_breaks()
    {
        var current = Read(ContractReferences.ShippingApi, "shipping-api.yaml");
        var corrected = current.Replace("#/components/schemas/Adress", "#/components/schemas/Address", StringComparison.Ordinal);

        var report = CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(corrected));

        Assert.Equal(["breaking", "2.0.0"], Verdict(report));
        Assert.Equal(["breaking", "breaking", "risky"], report.Changes.Values.Select(classified => classified.Verdict.Identifier()));
        Assert.Equal(["required", "required", "unresolved"], report.Changes.Values.Select(classified => classified.Change.Fact.Facet.Kind.Identifier));
        Assert.Equal(["body", "destination", "street"], report.Changes.Values[0].Change.Fact.Place.Location);
    }

    [Fact]
    public void Parameters_headers_arrays_combinations_and_recursion_are_read()
    {
        const string Current = """
            openapi: 3.1.0
            info:
              title: Tree API
              version: "2"
            paths:
              /nodes:
                parameters:
                  - $ref: '#/components/parameters/Limit'
                get:
                  parameters:
                    - name: X-Trace
                      in: header
                      schema:
                        type: string
                  responses:
                    '200':
                      $ref: '#/components/responses/Nodes'
            components:
              parameters:
                Limit:
                  name: limit
                  in: query
                  schema:
                    type: integer
              responses:
                Nodes:
                  description: Nodes
                  headers:
                    X-Count:
                      required: true
                      schema:
                        type: integer
                  content:
                    application/json:
                      schema:
                        type: array
                        items:
                          $ref: '#/components/schemas/Node'
              schemas:
                Node:
                  allOf:
                    - $ref: 'common.yaml#/components/schemas/Base'
                    - type: [object, 'null']
                      properties:
                        children:
                          type: array
                          items:
                            $ref: '#/components/schemas/Node'
            """;
        var proposed = Current.Replace("required: true\n", "required: false\n", StringComparison.Ordinal)
            .Replace("in: query", "in: query\n      required: true", StringComparison.Ordinal);

        var report = CompatibilityClassifier.Classify(shapes.Shape(Current), shapes.Shape(proposed));

        Assert.Equal(
            [
                ["GET /nodes", "200", "header.X-Count", "required", "", "removed", "breaking"],
                ["GET /nodes", "request", "query.limit", "required", "", "added", "breaking"],
            ],
            Rows(report));
        Assert.Equal(["breaking", "3"], Verdict(report));
        Assert.Contains(
            shapes.Shape(Current).Facts.Values,
            fact => string.Join('.', fact.Place.Location) == "body.[].children" && fact.Facet.Value == "array");
    }

    // allOf overlay: a member that only lists required names requires the properties of the referenced schema
    [Fact]
    public void A_field_required_by_an_all_of_overlay_is_required()
    {
        var report = CompatibilityClassifier.Classify(Shape("email-optional.yaml"), Shape("email-required-by-overlay.yaml"));

        Assert.Equal([["POST /orders", "request", "body.customer.email", "required", "", "added", "breaking"]], Rows(report));
        Assert.Empty(Rows(CompatibilityClassifier.Classify(
            Shape("openapi.yaml"),
            shapes.Shape(Order("email-required-by-overlay.yaml").Replace("required: [id]", "required: [id, email]", StringComparison.Ordinal)))));
    }

    [Fact]
    public void A_response_field_that_may_now_be_null_is_risky_for_clients()
    {
        var report = Classify("status-nullable.yaml");

        Assert.Equal(["risky", "1.4.0"], Verdict(report));
        Assert.Equal(
            [
                ["POST /orders", "201", "body.status", "nullable", "", "added", "risky"],
                ["GET /orders/{orderId}", "200", "body.status", "nullable", "", "added", "risky"],
            ],
            Rows(report));
        var openApi31 = Order("openapi.yaml").Replace("openapi: 3.0.3", "openapi: 3.1.0", StringComparison.Ordinal);
        Assert.Equal(
            Rows(report),
            Rows(CompatibilityClassifier.Classify(
                shapes.Shape(openApi31),
                shapes.Shape(openApi31.Replace("status:\n          type: string", "status:\n          type: [string, 'null']", StringComparison.Ordinal)))));
    }

    [Fact]
    public void A_request_body_that_becomes_required_breaks_its_clients() =>
        Assert.Equal(
            [["POST /orders", "request", "body", "required", "", "added", "breaking"]],
            Rows(CompatibilityClassifier.Classify(Shape("body-optional.yaml"), Shape("openapi.yaml"))));

    [Fact]
    public void A_query_parameter_added_to_a_request_is_compatible()
    {
        var current = Order("openapi.yaml");
        var proposed = current.Replace(
            "          schema:\n            type: string\n      responses:",
            "          schema:\n            type: string\n        - name: lang\n          in: query\n          schema:\n            type: string\n      responses:",
            StringComparison.Ordinal);

        Assert.Equal(
            [["GET /orders/{orderId}", "request", "query.lang", "parameter", "", "added", "compatible"]],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(proposed))));
    }

    [Fact]
    public void An_enumeration_on_a_free_request_field_breaks()
    {
        var current = Order("openapi.yaml");
        var proposed = current.Replace("        id:\n          type: string\n", "        id:\n          type: string\n          enum: [C-1, C-2]\n", StringComparison.Ordinal);

        Assert.Equal(
            [["POST /orders", "request", "body.customer.id", "enumeration", "", "added", "breaking"]],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(proposed))));
    }

    // Wrapping a schema in a oneOf keeps it as the alternative of its name: only the new alternative is a change, risky
    // in a response, compatible in a request
    [Fact]
    public void A_schema_wrapped_in_a_one_of_only_adds_the_new_alternative()
    {
        var current = Order("openapi.yaml");
        var proposed = current
            .Replace(
                "              schema:\n                $ref: '#/components/schemas/Order'\n  /orders/{orderId}",
                "              schema:\n                oneOf:\n                  - $ref: '#/components/schemas/Order'\n"
                + "                  - $ref: '#/components/schemas/Customer'\n  /orders/{orderId}",
                StringComparison.Ordinal)
            .Replace(
                "            schema:\n              $ref: '#/components/schemas/OrderCreation'\n",
                "            schema:\n              anyOf:\n                - $ref: '#/components/schemas/OrderCreation'\n"
                + "                - $ref: '#/components/schemas/Customer'\n",
                StringComparison.Ordinal);

        var report = CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(proposed));

        Assert.Equal(["risky", "1.4.0"], Verdict(report));
        Assert.Equal(
            [
                ["POST /orders", "201", "body.[oneOf].Customer", "alternative", "Customer", "added", "risky"],
                ["POST /orders", "request", "body.[anyOf].Customer", "alternative", "Customer", "added", "compatible"],
            ],
            Rows(report));
    }

    // A request body typed like the schema it wraps in a oneOf changes nothing but the new alternative; a property named
    // like an alternative is its own place
    [Fact]
    public void A_typed_wrapper_and_a_property_named_like_an_alternative_are_classified()
    {
        var current = Order("openapi.yaml");
        var wrapped = current.Replace(
            "            schema:\n              $ref: '#/components/schemas/OrderCreation'\n",
            "            schema:\n              type: object\n              oneOf:\n"
            + "                - $ref: '#/components/schemas/OrderCreation'\n"
            + "                - $ref: '#/components/schemas/Customer'\n",
            StringComparison.Ordinal);
        var named = wrapped.Replace(
            "        customer:\n          $ref: '#/components/schemas/Customer'\n",
            "        customer:\n          $ref: '#/components/schemas/Customer'\n        oneOf Customer:\n"
            + "          type: object\n        '[oneOf]':\n          type: object\n",
            StringComparison.Ordinal);

        Assert.Equal(
            [["POST /orders", "request", "body.[oneOf].Customer", "alternative", "Customer", "added", "compatible"]],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(wrapped))));
        Assert.Equal("compatible", Verdict(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(named)))[0]);
    }

    // A property whose reference names nothing is still a property: removing it from a response, or adding it as required
    // to a request, breaks
    [Fact]
    public void A_property_with_a_reference_to_nothing_is_still_classified()
    {
        var current = Order("openapi.yaml").Replace(
            "        status:\n          type: string\n",
            "        customer:\n          $ref: '#/components/schemas/Custmer'\n        status:\n          type: string\n",
            StringComparison.Ordinal);
        var withoutCustomer = Order("openapi.yaml");
        var phoneRequired = withoutCustomer
            .Replace("      required: [id, email]", "      required: [id, email, phone]", StringComparison.Ordinal)
            .Replace("          format: email\n", "          format: email\n        phone:\n          $ref: '#/components/schemas/Phnoe'\n", StringComparison.Ordinal);

        Assert.Equal(
            [
                ["POST /orders", "201", "body.customer", "property", "", "removed", "breaking"],
                ["GET /orders/{orderId}", "200", "body.customer", "property", "", "removed", "breaking"],
            ],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(withoutCustomer))));
        Assert.Equal(
            [["POST /orders", "request", "body.customer.phone", "property", "", "added", "breaking"]],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(withoutCustomer), shapes.Shape(phoneRequired))));
    }

    // An alternative holds its own facts: PayPal accepted by a request, though it requires an email, and PayPal no longer
    // answered, are compatible
    [Fact]
    public void An_alternative_added_to_a_request_or_removed_from_a_response_is_compatible()
    {
        var report = CompatibilityClassifier.Classify(Shape("payment-card-only.yaml"), Shape("payment-paypal.yaml"));

        Assert.Equal(["compatible", "1.4.0"], Verdict(report));
        Assert.Equal(
            [
                ["POST /orders", "201", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "removed", "compatible"],
                ["GET /orders/{orderId}", "200", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "removed", "compatible"],
                ["POST /orders", "request", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "added", "compatible"],
            ],
            Rows(report));
        Assert.Equal(
            [
                ["POST /orders", "request", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "removed", "breaking"],
                ["POST /orders", "201", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "added", "risky"],
                ["GET /orders/{orderId}", "200", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "added", "risky"],
            ],
            Rows(CompatibilityClassifier.Classify(Shape("payment-paypal.yaml"), Shape("payment-card-only.yaml"))));
    }

    // In a request, one type more widens what is accepted, no type at all relaxes it, and a body that may be sent where
    // none was is compatible
    [Fact]
    public void A_request_that_accepts_more_is_compatible()
    {
        var current = Order("openapi.yaml").Replace("openapi: 3.0.3", "openapi: 3.1.0", StringComparison.Ordinal);
        var widened = current.Replace("        id:\n          type: string\n", "        id:\n          type: [string, integer]\n", StringComparison.Ordinal);
        var relaxed = current.Replace("        id:\n          type: string\n", "        id:\n          description: Any id\n", StringComparison.Ordinal);
        var withBody = current.Replace(
            "      operationId: readOrder\n",
            "      operationId: readOrder\n      requestBody:\n        content:\n          application/json:\n            schema:\n              type: object\n",
            StringComparison.Ordinal);

        Assert.Equal(
            [["POST /orders", "request", "body.customer.id", "type", "integer", "added", "compatible"]],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(widened))));
        Assert.Equal(
            [["POST /orders", "request", "body.customer.id", "type", "string", "removed", "compatible"]],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(relaxed))));
        Assert.Equal(
            [["GET /orders/{orderId}", "request", "body", "body", "", "added", "compatible"]],
            Rows(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(withBody))));
    }

    // A schema referenced twice at every level doubles at each: its shape is refused as too large, fast, never expanded
    [Fact]
    public void An_exponential_chain_of_references_is_refused_as_too_large()
    {
        var contract = Doubling(string.Empty);

        var clock = Stopwatch.StartNew();
        var refused = Assert.Throws<ContractNotReadableException>(() => shapes.Shape(contract));

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10));
        Assert.Equal(ContractNotReadableReason.TooLarge, refused.Reason);
    }

    // Padding a contract with text buys its shape no more facts than the limit: a megabyte of description does not let the
    // exponential chain fill the heap
    [Fact]
    public void A_contract_padded_with_text_is_still_refused_fast_as_too_large()
    {
        var contract = Doubling(new string('x', 1024 * 1024));

        var clock = Stopwatch.StartNew();
        var refused = Assert.Throws<ContractNotReadableException>(() => shapes.Shape(contract));

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10));
        Assert.Equal(ContractNotReadableReason.TooLarge, refused.Reason);
        Assert.Equal(
            ContractNotReadableReason.TooLarge,
            Assert.Throws<ContractNotReadableException>(() => new YamlContractShapes(10).Shape(Order("openapi.yaml"))).Reason);
    }

    // No YAML beyond 3 MiB is read: a larger contract is too large to compare, never unreadable
    [Fact]
    public void A_contract_larger_than_the_reader_reads_is_too_large()
    {
        var contract = "openapi: 3.0.3\ninfo: {title: Big, version: 1.0.0, description: '" + new string('x', 3 * 1024 * 1024) + "'}\npaths: {}\n";

        Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => shapes.Shape(contract)).Reason);
    }

    [Fact]
    public void A_deep_chain_of_references_is_refused_not_overflowed()
    {
        var schemas = string.Concat(Enumerable.Range(0, 5_000).Select(level => $"    S{level}:\n      allOf:\n        - $ref: '#/components/schemas/S{level + 1}'\n"));
        var contract = $$"""
            openapi: 3.0.3
            info: {title: Chain, version: 1.0.0}
            paths:
              /chains:
                get:
                  responses:
                    '200':
                      description: Chain
                      content:
                        application/json:
                          schema:
                            $ref: '#/components/schemas/S0'
            components:
              schemas:
            {{schemas}}
            """;

        Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => shapes.Shape(contract)).Reason);
    }

    [Fact]
    public void Parameters_of_another_file_keep_their_own_place()
    {
        const string Contract = """
            openapi: 3.0.3
            info: {title: Ping, version: 1.0.0}
            paths:
              /ping:
                get:
                  parameters:
                    - $ref: 'common.yaml#/components/parameters/Limit'
                    - $ref: 'common.yaml#/components/parameters/Offset'
                  responses:
                    '204':
                      description: Pong
            """;

        Assert.Equal(
            [["$ref", "./common.yaml#/components/parameters/Limit"], ["$ref", "./common.yaml#/components/parameters/Offset"]],
            shapes.Shape(Contract).Facts.Values.Where(fact => fact.Facet.Kind == FacetKind.Parameter).Select(fact => fact.Place.Location.ToArray()));
    }

    [Fact]
    public void A_json_contract_is_read()
    {
        const string Json = """
            {"openapi": "3.0.3", "info": {"title": "Ping", "version": "1.0.0"},
             "paths": {"/ping": {"get": {"responses": {"204": {"description": "Pong"}}}}}}
            """;

        var shape = shapes.Shape(Json);

        Assert.Equal(new ContractVersion("1.0.0"), shape.Version);
        Assert.Equal(
            [FactPlace.Of(new OperationKey("GET /ping")), FactPlace.Of(new OperationKey("GET /ping")).Response("204")],
            shape.Facts.Values.Select(fact => fact.Place));
    }

    [Fact]
    public void A_document_that_is_not_open_api_3_is_not_readable()
    {
        Assert.Equal(ContractNotReadableReason.NotOpenApi, Assert.Throws<ContractNotReadableException>(() => shapes.Shape("swagger: '2.0'\ninfo: {}\n")).Reason);
        Assert.Equal(ContractNotReadableReason.NotOpenApi, Assert.Throws<ContractNotReadableException>(() => shapes.Shape("not: [yaml")).Reason);
    }

    private static string Doubling(string padding)
    {
        var schemas = string.Concat(Enumerable.Range(0, 30).Select(level =>
            $"    S{level}:\n      type: object\n      properties:\n        left:\n          $ref: '#/components/schemas/S{level + 1}'\n        right:\n          $ref: '#/components/schemas/S{level + 1}'\n"));
        var description = padding.Length == 0 ? string.Empty : $", description: '{padding}'";
        return $$"""
            openapi: 3.0.3
            info: {title: Tree, version: 1.0.0{{description}}}
            paths:
              /trees:
                get:
                  responses:
                    '200':
                      description: Tree
                      content:
                        application/json:
                          schema:
                            $ref: '#/components/schemas/S0'
            components:
              schemas:
            {{schemas}}
            """;
    }

    private static string Order(string file) => Read(ContractReferences.OrderApi, file);

    private static string Read(string dataset, string file) => ContractReferences.Read(dataset, file);

    private ContractShape Shape(string file) => shapes.Shape(Order(file));

    private CompatibilityReport Classify(string proposed) => CompatibilityClassifier.Classify(Shape("openapi.yaml"), Shape(proposed));

    private static string[] Verdict(CompatibilityReport report) => [report.Compatibility.Identifier, report.Suggested?.Text ?? string.Empty];

    private static List<string[]> Rows(CompatibilityReport report) => [.. report.Changes.Values.Select(Row)];

    private static string[] Row(ClassifiedChange classified)
    {
        var place = classified.Change.Fact.Place;
        return
        [
            place.Operation, place.Part, string.Join('.', place.Location), classified.Change.Fact.Facet.Kind.Identifier,
            classified.Change.Fact.Facet.Value, classified.Change.Sign.Identifier(), classified.Verdict.Identifier(),
        ];
    }
}
