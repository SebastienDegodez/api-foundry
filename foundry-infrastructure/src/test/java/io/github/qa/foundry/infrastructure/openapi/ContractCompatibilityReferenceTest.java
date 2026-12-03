package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.domain.contract.ClassifiedChange;
import io.github.qa.foundry.domain.contract.CompatibilityClassifier;
import io.github.qa.foundry.domain.contract.CompatibilityReport;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.FactPlace;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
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

   // The correction of the audit: the reference now resolves, the 400 is new
   @Test
   void theCorrectionOfTheAuditIsRiskyForClients() {
      String dataset = "src/test/resources/reference/order-api-1.3-correction/";
      CompatibilityReport report = new CompatibilityClassifier().classify(shapes.shape(read(dataset + "openapi.yaml")),
            shapes.shape(read(dataset + "openapi.corrected.yaml")));

      assertEquals(List.of("risky", "1.4"), verdict(report));
      assertEquals(List.of(List.of("POST /orders", "400", "", "response", "", "added", "risky"),
            List.of("POST /orders", "request", "body.shippingAddress", "type", "object", "added", "compatible"),
            List.of("POST /orders", "request", "body.shippingAddress.street", "property", "", "added", "compatible"),
            List.of("POST /orders", "request", "body.shippingAddress.city", "property", "", "added", "compatible")),
            rows(report));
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
