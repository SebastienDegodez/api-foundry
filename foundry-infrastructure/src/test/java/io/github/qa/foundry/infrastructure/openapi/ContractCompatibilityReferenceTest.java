package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTimeoutPreemptively;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.domain.contract.ClassifiedChange;
import io.github.qa.foundry.domain.contract.CompatibilityClassifier;
import io.github.qa.foundry.domain.contract.CompatibilityReport;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.FacetKind;
import io.github.qa.foundry.domain.contract.FactPlace;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The acceptance criteria of the compatibility (E1.14, E1.12) on the reference
 * pairs of {@code reference/order-api-1.3-compatibility/}, read by the real
 * shape reader and classified by {@code diff.classifier v1}: the same pairs as
 * contract-compatibility.feature, which proves the use cases with their shapes.
 */
class ContractCompatibilityReferenceTest {
   private static final String DATASET = "src/test/resources/reference/order-api-1.3-compatibility/";

   private final SwaggerContractShapes shapes = new SwaggerContractShapes();

   // AC-01 — Changement cassant (FR-114, FR-112)
   @Test
   void AC01_removingAnEnumValueBreaksAndCallsForAMajorVersion() {
      CompatibilityReport report = classify("paid-removed.yaml");

      assertEquals(List.of("breaking", "2.0.0"), verdict(report));
      assertEquals(
            List.of(List.of("POST /orders", "201", "body.status", "enum-value", "PAID", "removed", "breaking"),
                  List.of("GET /orders/{orderId}", "200", "body.status", "enum-value", "PAID", "removed", "breaking")),
            rows(report));
   }

   // AC-02 — Changement compatible (FR-114)
   @Test
   void AC02_aRequestFieldMadeOptionalIsCompatible() {
      CompatibilityReport report = classify("email-optional.yaml");

      assertEquals(List.of("compatible", "1.4.0"), verdict(report));
      assertEquals(
            List.of(List.of("POST /orders", "request", "body.customer.email", "required", "", "removed", "compatible")),
            rows(report));
   }

   // AC-03 — Ajout en réponse risqué (FR-114)
   @Test
   void AC03_anEnumValueAddedToAResponseIsRiskyForClients() {
      CompatibilityReport report = classify("shipped-added.yaml");

      assertEquals(List.of("risky", "1.4.0"), verdict(report));
      assertEquals(
            List.of(List.of("POST /orders", "201", "body.status", "enum-value", "SHIPPED", "added", "risky"),
                  List.of("GET /orders/{orderId}", "200", "body.status", "enum-value", "SHIPPED", "added", "risky")),
            rows(report));
   }

   @Test
   void aRequiredPropertyAddedToTheRequestIsOneBreakingChange() {
      CompatibilityReport report = classify("phone-required.yaml");

      assertEquals(
            List.of(List.of("POST /orders", "request", "body.customer.phone", "property", "", "added", "breaking")),
            rows(report));
   }

   @Test
   void aRemovedOperationIsOneBreakingChange() {
      assertEquals(List.of(List.of("GET /orders/{orderId}", "", "", "operation", "", "removed", "breaking")),
            rows(classify("read-removed.yaml")));
   }

   @Test
   void aNewDescriptionLeavesTheShapeUnchanged() {
      CompatibilityReport report = classify("description-changed.yaml");

      assertEquals(List.of("unchanged", "1.3.1"), verdict(report));
      assertEquals(List.of(), rows(report));
   }

   // The correction of the audit: the reference named nothing and now resolves
   // to an address, a shape its consumers never saw; the 400 is new
   @Test
   void theCorrectionOfTheAuditResolvesAReferenceAndAddsAResponse() {
      String dataset = "src/test/resources/reference/order-api-1.3-correction/";
      CompatibilityReport report = new CompatibilityClassifier().classify(shapes.shape(read(dataset + "openapi.yaml")),
            shapes.shape(read(dataset + "openapi.corrected.yaml")));

      assertEquals(List.of("risky", "1.4"), verdict(report));
      assertEquals(
            List.of(
                  List.of("POST /orders", "request", "body.shippingAddress", "unresolved",
                        "#/components/schemas/Adress", "removed", "risky"),
                  List.of("POST /orders", "400", "", "response", "", "added", "risky")),
            rows(report));
   }

   @Test
   void aReferenceThatNoLongerNamesAnythingBreaksTheContract() {
      String dataset = "src/test/resources/reference/order-api-1.3-correction/";
      CompatibilityReport report = new CompatibilityClassifier().classify(
            shapes.shape(read(dataset + "openapi.corrected.yaml")), shapes.shape(read(dataset + "openapi.yaml")));

      assertEquals("breaking", verdict(report).getFirst());
      assertEquals(List.of("POST /orders", "request", "body.shippingAddress", "unresolved",
            "#/components/schemas/Adress", "added", "breaking"), rows(report).getLast());
   }

   @Test
   void parametersHeadersArraysCombinationsAndRecursionAreRead() {
      String current = """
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
      String proposed = current.replace("required: true\n", "required: false\n").replace("in: query",
            "in: query\n      required: true");

      CompatibilityReport report = new CompatibilityClassifier().classify(shapes.shape(current),
            shapes.shape(proposed));

      assertEquals(List.of(List.of("GET /nodes", "200", "header.X-Count", "required", "", "removed", "breaking"),
            List.of("GET /nodes", "request", "query.limit", "required", "", "added", "breaking")), rows(report));
      assertEquals(List.of("breaking", "3"), verdict(report));
      assertEquals(true,
            shapes.shape(current).facts().values().stream()
                  .anyMatch(fact -> String.join(".", fact.place().location()).equals("body.[].children")
                        && fact.facet().value().equals("array")));
   }

   // allOf overlay: a member that only lists required names requires the
   // properties of the referenced schema
   @Test
   void aFieldRequiredByAnAllOfOverlayIsRequired() {
      CompatibilityReport report = new CompatibilityClassifier().classify(
            shapes.shape(read(DATASET + "email-optional.yaml")),
            shapes.shape(read(DATASET + "email-required-by-overlay.yaml")));

      assertEquals(
            List.of(List.of("POST /orders", "request", "body.customer.email", "required", "", "added", "breaking")),
            rows(report));
      assertEquals(List.of(),
            rows(new CompatibilityClassifier().classify(shapes.shape(read(DATASET + "openapi.yaml")),
                  shapes.shape(read(DATASET + "email-required-by-overlay.yaml").replace("required: [id]",
                        "required: [id, email]")))));
   }

   @Test
   void aResponseFieldThatMayNowBeNullIsRiskyForClients() {
      CompatibilityReport report = classify("status-nullable.yaml");

      assertEquals(List.of("risky", "1.4.0"), verdict(report));
      assertEquals(
            List.of(List.of("POST /orders", "201", "body.status", "nullable", "", "added", "risky"),
                  List.of("GET /orders/{orderId}", "200", "body.status", "nullable", "", "added", "risky")),
            rows(report));
      String openApi31 = read(DATASET + "openapi.yaml").replace("openapi: 3.0.3", "openapi: 3.1.0");
      assertEquals(rows(report), rows(new CompatibilityClassifier().classify(shapes.shape(openApi31), shapes.shape(
            openApi31.replace("status:\n          type: string", "status:\n          type: [string, 'null']")))));
   }

   @Test
   void aRequestBodyThatBecomesRequiredBreaksItsClients() {
      CompatibilityReport report = new CompatibilityClassifier()
            .classify(shapes.shape(read(DATASET + "body-optional.yaml")), shapes.shape(read(DATASET + "openapi.yaml")));

      assertEquals(List.of(List.of("POST /orders", "request", "body", "required", "", "added", "breaking")),
            rows(report));
   }

   @Test
   void anEnumerationOnAFreeRequestFieldBreaks() {
      String current = read(DATASET + "openapi.yaml");
      String proposed = current.replace("        id:\n          type: string\n",
            "        id:\n          type: string\n          enum: [C-1, C-2]\n");

      assertEquals(
            List.of(List.of("POST /orders", "request", "body.customer.id", "enumeration", "", "added", "breaking")),
            rows(new CompatibilityClassifier().classify(shapes.shape(current), shapes.shape(proposed))));
   }

   // Wrapping a schema in a oneOf keeps it as the alternative of its name: only
   // the new alternative is a change, risky in a response, compatible in a request
   @Test
   void aSchemaWrappedInAOneOfOnlyAddsTheNewAlternative() {
      String current = read(DATASET + "openapi.yaml");
      String proposed = current.replace(
            "              schema:\n                $ref: '#/components/schemas/Order'\n  /orders/{orderId}",
            "              schema:\n                oneOf:\n                  - $ref: '#/components/schemas/Order'\n"
                  + "                  - $ref: '#/components/schemas/Customer'\n  /orders/{orderId}")
            .replace("            schema:\n              $ref: '#/components/schemas/OrderCreation'\n",
                  "            schema:\n              anyOf:\n                - $ref: '#/components/schemas/OrderCreation'\n"
                        + "                - $ref: '#/components/schemas/Customer'\n");

      CompatibilityReport report = new CompatibilityClassifier().classify(shapes.shape(current),
            shapes.shape(proposed));

      assertEquals(List.of("risky", "1.4.0"), verdict(report));
      assertEquals(List.of(
            List.of("POST /orders", "201", "body.[oneOf].Customer", "alternative", "Customer", "added", "risky"),
            List.of("POST /orders", "request", "body.[anyOf].Customer", "alternative", "Customer", "added",
                  "compatible")),
            rows(report));
   }

   // A request body typed like the schema it wraps in a oneOf changes nothing but
   // the new alternative; a property named like an alternative is its own place
   @Test
   void aTypedWrapperAndAPropertyNamedLikeAnAlternativeAreClassified() {
      String current = read(DATASET + "openapi.yaml");
      String wrapped = current.replace(
            "            schema:\n              $ref: '#/components/schemas/OrderCreation'\n",
            "            schema:\n              type: object\n              oneOf:\n"
                  + "                - $ref: '#/components/schemas/OrderCreation'\n"
                  + "                - $ref: '#/components/schemas/Customer'\n");
      String named = wrapped.replace("        customer:\n          $ref: '#/components/schemas/Customer'\n",
            "        customer:\n          $ref: '#/components/schemas/Customer'\n        oneOf Customer:\n"
                  + "          type: object\n        '[oneOf]':\n          type: object\n");

      assertEquals(
            List.of(List.of("POST /orders", "request", "body.[oneOf].Customer", "alternative", "Customer", "added",
                  "compatible")),
            rows(new CompatibilityClassifier().classify(shapes.shape(current), shapes.shape(wrapped))));
      assertEquals("compatible",
            verdict(new CompatibilityClassifier().classify(shapes.shape(current), shapes.shape(named))).getFirst());
   }

   // A property whose reference names nothing is still a property: removing it
   // from a response, or adding it as required to a request, breaks
   @Test
   void aPropertyWithAReferenceToNothingIsStillClassified() {
      String current = read(DATASET + "openapi.yaml").replace("        status:\n          type: string\n",
            "        customer:\n          $ref: '#/components/schemas/Custmer'\n        status:\n          type: string\n");
      String withoutCustomer = read(DATASET + "openapi.yaml");
      String phoneRequired = withoutCustomer
            .replace("      required: [id, email]", "      required: [id, email, phone]")
            .replace("          format: email\n",
                  "          format: email\n        phone:\n          $ref: '#/components/schemas/Phnoe'\n");

      assertEquals(
            List.of(List.of("POST /orders", "201", "body.customer", "property", "", "removed", "breaking"),
                  List.of("GET /orders/{orderId}", "200", "body.customer", "property", "", "removed", "breaking")),
            rows(new CompatibilityClassifier().classify(shapes.shape(current), shapes.shape(withoutCustomer))));
      assertEquals(
            List.of(List.of("POST /orders", "request", "body.customer.phone", "property", "", "added", "breaking")),
            rows(new CompatibilityClassifier().classify(shapes.shape(withoutCustomer), shapes.shape(phoneRequired))));
   }

   // An alternative holds its own facts: PayPal accepted by a request, though it
   // requires an email, and PayPal no longer answered, are compatible
   @Test
   void anAlternativeAddedToARequestOrRemovedFromAResponseIsCompatible() {
      CompatibilityReport report = new CompatibilityClassifier().classify(
            shapes.shape(read(DATASET + "payment-card-only.yaml")),
            shapes.shape(read(DATASET + "payment-paypal.yaml")));

      assertEquals(List.of("compatible", "1.4.0"), verdict(report));
      assertEquals(List.of(
            List.of("POST /orders", "201", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "removed",
                  "compatible"),
            List.of("GET /orders/{orderId}", "200", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "removed",
                  "compatible"),
            List.of("POST /orders", "request", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "added",
                  "compatible")),
            rows(report));
      assertEquals(List.of(
            List.of("POST /orders", "request", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "removed",
                  "breaking"),
            List.of("POST /orders", "201", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "added", "risky"),
            List.of("GET /orders/{orderId}", "200", "body.payment.[oneOf].Paypal", "alternative", "Paypal", "added",
                  "risky")),
            rows(new CompatibilityClassifier().classify(shapes.shape(read(DATASET + "payment-paypal.yaml")),
                  shapes.shape(read(DATASET + "payment-card-only.yaml")))));
   }

   // In a request, one type more widens what is accepted, no type at all relaxes
   // it, and a body that may be sent where none was is compatible
   @Test
   void aRequestThatAcceptsMoreIsCompatible() {
      String current = read(DATASET + "openapi.yaml").replace("openapi: 3.0.3", "openapi: 3.1.0");
      String widened = current.replace("        id:\n          type: string\n",
            "        id:\n          type: [string, integer]\n");
      String relaxed = current.replace("        id:\n          type: string\n",
            "        id:\n          description: Any id\n");
      String withBody = current.replace("      operationId: readOrder\n",
            "      operationId: readOrder\n"
                  + "      requestBody:\n        content:\n          application/json:\n            schema:\n"
                  + "              type: object\n");

      assertEquals(
            List.of(List.of("POST /orders", "request", "body.customer.id", "type", "integer", "added", "compatible")),
            rows(new CompatibilityClassifier().classify(shapes.shape(current), shapes.shape(widened))));
      assertEquals(
            List.of(List.of("POST /orders", "request", "body.customer.id", "type", "string", "removed", "compatible")),
            rows(new CompatibilityClassifier().classify(shapes.shape(current), shapes.shape(relaxed))));
      assertEquals(List.of(List.of("GET /orders/{orderId}", "request", "body", "body", "", "added", "compatible")),
            rows(new CompatibilityClassifier().classify(shapes.shape(current), shapes.shape(withBody))));
   }

   // A schema referenced twice at every level doubles at each: its shape is
   // refused as too large, fast, never expanded
   @Test
   void anExponentialChainOfReferencesIsRefusedAsTooLarge() {
      StringBuilder schemas = new StringBuilder();
      for (int level = 0; level < 30; level++) {
         schemas.append("    S").append(level).append(":\n      type: object\n      properties:\n")
               .append("        left:\n          $ref: '#/components/schemas/S").append(level + 1).append("'\n")
               .append("        right:\n          $ref: '#/components/schemas/S").append(level + 1).append("'\n");
      }
      String contract = """
            openapi: 3.0.3
            info: {title: Tree, version: 1.0.0}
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
            """ + schemas;

      ContractNotReadable refused = assertTimeoutPreemptively(Duration.ofSeconds(10),
            () -> assertThrows(ContractNotReadable.class, () -> shapes.shape(contract)));
      assertEquals(ContractNotReadable.Reason.TOO_LARGE, refused.reason());
   }

   // Padding a contract with text buys its shape no more facts than the limit:
   // a megabyte of description does not let the exponential chain fill the heap
   @Test
   void aContractPaddedWithTextIsStillRefusedFastAsTooLarge() {
      StringBuilder schemas = new StringBuilder();
      for (int level = 0; level < 30; level++) {
         schemas.append("    S").append(level).append(":\n      type: object\n      properties:\n")
               .append("        left:\n          $ref: '#/components/schemas/S").append(level + 1).append("'\n")
               .append("        right:\n          $ref: '#/components/schemas/S").append(level + 1).append("'\n");
      }
      String contract = """
            openapi: 3.0.3
            info: {title: Tree, version: 1.0.0, description: '%s'}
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
            """.formatted("x".repeat(1024 * 1024)) + schemas;

      ContractNotReadable refused = assertTimeoutPreemptively(Duration.ofSeconds(10),
            () -> assertThrows(ContractNotReadable.class, () -> shapes.shape(contract)));
      assertEquals(ContractNotReadable.Reason.TOO_LARGE, refused.reason());
      assertEquals(ContractNotReadable.Reason.TOO_LARGE, assertThrows(ContractNotReadable.class,
            () -> new SwaggerContractShapes(10).shape(read(DATASET + "openapi.yaml"))).reason());
   }

   // swagger-parser reads no YAML beyond 3 MiB: a larger contract is too large to
   // compare, never unreadable
   @Test
   void aContractLargerThanTheParserReadsIsTooLarge() {
      String contract = "openapi: 3.0.3\ninfo: {title: Big, version: 1.0.0, description: '%s'}\npaths: {}\n"
            .formatted("x".repeat(3 * 1024 * 1024));

      assertEquals(ContractNotReadable.Reason.TOO_LARGE,
            assertThrows(ContractNotReadable.class, () -> shapes.shape(contract)).reason());
   }

   @Test
   void aDeepChainOfReferencesIsRefusedNotOverflowed() {
      StringBuilder schemas = new StringBuilder();
      for (int level = 0; level < 5_000; level++) {
         schemas.append("    S").append(level).append(":\n      allOf:\n        - $ref: '#/components/schemas/S")
               .append(level + 1).append("'\n");
      }
      String contract = """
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
            """ + schemas;

      assertEquals(ContractNotReadable.Reason.TOO_LARGE,
            assertThrows(ContractNotReadable.class, () -> shapes.shape(contract)).reason());
   }

   @Test
   void parametersOfAnotherFileKeepTheirOwnPlace() {
      String contract = """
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

      assertEquals(
            List.of(List.of("$ref", "./common.yaml#/components/parameters/Limit"),
                  List.of("$ref", "./common.yaml#/components/parameters/Offset")),
            shapes.shape(contract).facts().values().stream().filter(fact -> fact.facet().kind() == FacetKind.PARAMETER)
                  .map(fact -> fact.place().location()).toList());
   }

   @Test
   void aJsonContractIsRead() {
      String json = """
            {"openapi": "3.0.3", "info": {"title": "Ping", "version": "1.0.0"},
             "paths": {"/ping": {"get": {"responses": {"204": {"description": "Pong"}}}}}}
            """;

      assertEquals(new ContractVersion("1.0.0"), shapes.shape(json).version());
      assertEquals(
            List.of(FactPlace.of(new io.github.qa.foundry.domain.shared.OperationKey("GET /ping")),
                  FactPlace.of(new io.github.qa.foundry.domain.shared.OperationKey("GET /ping")).response("204")),
            shapes.shape(json).facts().values().stream().map(fact -> fact.place()).toList());
   }

   @Test
   void aDocumentThatIsNotOpenApi3IsNotReadable() {
      assertThrows(ContractNotReadable.class, () -> shapes.shape("swagger: '2.0'\ninfo: {}\n"));
      assertThrows(ContractNotReadable.class, () -> shapes.shape("not: [yaml"));
   }

   private CompatibilityReport classify(String proposed) {
      return new CompatibilityClassifier().classify(shapes.shape(read(DATASET + "openapi.yaml")),
            shapes.shape(read(DATASET + proposed)));
   }

   private static List<String> verdict(CompatibilityReport report) {
      return List.of(report.compatibility().identifier(), report.suggested().map(ContractVersion::text).orElse(""));
   }

   private static List<List<String>> rows(CompatibilityReport report) {
      return report.changes().values().stream().map(ContractCompatibilityReferenceTest::row).toList();
   }

   private static List<String> row(ClassifiedChange classified) {
      FactPlace place = classified.change().fact().place();
      return List.of(place.operation(), place.part(), String.join(".", place.location()),
            classified.change().fact().facet().kind().identifier(), classified.change().fact().facet().value(),
            classified.change().sign().identifier(), classified.verdict().identifier());
   }

   private static String read(String file) {
      try {
         return Files.readString(Path.of(file));
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
