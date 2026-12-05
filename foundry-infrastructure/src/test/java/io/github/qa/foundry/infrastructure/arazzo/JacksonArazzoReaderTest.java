package io.github.qa.foundry.infrastructure.arazzo;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.ArazzoNotReadable;
import io.github.qa.foundry.domain.design.ArazzoDocument;
import io.github.qa.foundry.domain.design.WrittenSource;
import io.github.qa.foundry.domain.design.WrittenStep;
import io.github.qa.foundry.domain.design.WrittenWorkflows;
import java.io.IOException;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The bounded reading of an existing Arazzo document (E3.8, §11 Données): the
 * reference {@code payer-une-commande.arazzo.yaml} read step by step, and every
 * hostile document refused with {@link ArazzoNotReadable}, never fetched nor
 * followed.
 */
class JacksonArazzoReaderTest {
   private final JacksonArazzoReader reader = new JacksonArazzoReader();

   @Test
   void readsEachStepOfTheReferenceWorkflow() throws IOException {
      WrittenWorkflows read = reader.read(document(reference()));

      assertEquals(1, read.workflows().size());
      assertEquals("payer-une-commande", read.workflows().getFirst().workflowId());
      List<WrittenStep> steps = read.workflows().getFirst().steps();
      assertEquals(List.of("createOrder", "payOrder", "getOrder", "getPayment"),
            steps.stream().map(WrittenStep::stepId).toList());
      assertEquals(Optional.of("payOrder"), steps.get(1).call().operation().identifier());
      assertEquals(Map.of("orderId", "$steps.createOrder.outputs.orderId"),
            steps.get(1).call().exchange().parameters());
      assertEquals(Map.of("orderId", "$response.body#/id"), steps.getFirst().call().exchange().results().outputs());
      assertEquals(List.of("$statusCode == 200", "$response.body#/status == 'PAID'"),
            steps.get(2).call().exchange().results().criteria());
   }

   @Test
   void readsAnOperationPathAndNeverFetchesTheSourceDescription() {
      WrittenWorkflows read = reader.read(document(valid("http://169.254.169.254/latest/meta-data", """
              - stepId: read
                operationPath: '{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get'
                parameters:
                  - reference: $components.parameters.orderId
                  - name: orderId
                    in: path
                    value: '%s'
            """.formatted("x".repeat(301)).indent(4))));

      WrittenStep step = read.workflows().getFirst().steps().getFirst();
      assertEquals(Optional.of("{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get"),
            step.call().operation().path());
      assertEquals(Optional.empty(), step.call().operation().identifier());
      assertTrue(step.call().exchange().parameters().isEmpty(), "a reference and a value too long are not read");
   }

   @Test
   void readsTheSourceDescriptionsAndEachOperationAsWrittenAndALiteralNumber() {
      String content = valid("../order-api-1.3.yaml", """
              - stepId: pay
                operationId: $sourceDescriptions.payments-api.payOrder
              - stepId: path
                operationPath: '{$sourceDescriptions.payments-api.url}#/paths/~1payments/post'
              - stepId: read
                operationId: $sourceDescriptions.order-api.getOrder
                parameters:
                  - name: page
                    in: query
                    value: 3
            """.indent(4)).replace("    type: openapi\n", """
                type: openapi
              - name: payments-api
                url: ../payments-api.yaml
                type: openapi
            """);

      WrittenWorkflows read = reader.read(document(content));
      List<WrittenStep> steps = read.workflows().getFirst().steps();

      assertEquals(List.of(new WrittenSource("order-api", "../order-api-1.3.yaml"),
            new WrittenSource("payments-api", "../payments-api.yaml")), read.sources());
      assertEquals(
            List.of(Optional.of("$sourceDescriptions.payments-api.payOrder"),
                  Optional.of("{$sourceDescriptions.payments-api.url}#/paths/~1payments/post")),
            List.of(steps.get(0).call().operation().identifier(), steps.get(1).call().operation().path()));
      assertEquals(Optional.of("$sourceDescriptions.order-api.getOrder"), steps.get(2).call().operation().identifier());
      assertEquals(Map.of("page", "3"), steps.get(2).call().exchange().parameters());
   }

   @Test
   void refusesADocumentLargerThanOneMebibyte() {
      String large = valid("../order-api-1.3.yaml", "") + "#" + "x".repeat(JacksonArazzoReader.LARGEST);

      assertEquals(List.of("larger than 1 MiB"), refused(large).findings());
   }

   @Test
   void refusesADocumentThatIsNotYamlOrTooDeep() {
      assertFalse(refused("arazzo: [unclosed").findings().isEmpty());
      assertFalse(refused("a: ".repeat(40) + "b").findings().isEmpty());
      assertEquals(List.of("not a mapping"), refused("- a list").findings());
   }

   @Test
   void refusesADocumentThatFailsTheArazzoCheck() {
      ArazzoNotReadable refusal = refused("""
            arazzo: 1.1.0
            info:
              title: Broken
              version: 1.0.0
            sourceDescriptions:
              - name: order-api
                url: ../order-api-1.3.yaml
            workflows:
              - workflowId: broken
                steps:
                  - stepId: read
                    operationId: getOrder
                    parameters:
                      - name: orderId
                        in: path
                        value: $steps.missing.outputs.orderId
            """);

      assertEquals("place-and-pay.arazzo.yaml", refusal.document());
      assertTrue(refusal.findings().stream().anyMatch(finding -> finding.contains("$steps.missing.outputs.orderId")),
            refusal.findings().toString());
      assertTrue(refusal.findings().size() <= JacksonArazzoReader.MOST_FINDINGS);
   }

   @Test
   void everySourceDescriptionIsReadPastTheTwentieth() {
      String extra = IntStream.rangeClosed(1, 24)
            .mapToObj(index -> "  - name: api-" + index + "\n    url: ../api-" + index + ".yaml\n    type: openapi\n")
            .collect(Collectors.joining());
      String content = valid("../order-api-1.3.yaml", "").replace("    type: openapi\n", "    type: openapi\n" + extra);

      List<WrittenSource> sources = reader.read(document(content)).sources();

      assertEquals(25, sources.size());
      assertEquals(new WrittenSource("api-24", "../api-24.yaml"), sources.getLast());
   }

   private ArazzoNotReadable refused(String content) {
      return assertThrows(ArazzoNotReadable.class, () -> reader.read(document(content)));
   }

   private static ArazzoDocument document(String content) {
      return new ArazzoDocument("place-and-pay.arazzo.yaml", content);
   }

   private static String valid(String url, String steps) {
      return """
            arazzo: 1.1.0
            info:
              title: Place and pay
              version: 1.0.0
            sourceDescriptions:
              - name: order-api
                url: %s
                type: openapi
            workflows:
              - workflowId: place-and-pay
                steps:
            %s""".formatted(url,
            steps.isEmpty() ? "      - stepId: create\n        operationId: createOrder\n" : steps);
   }

   private static String reference() throws IOException {
      try (InputStream stream = JacksonArazzoReaderTest.class.getClassLoader()
            .getResourceAsStream("reference/arazzo-order-flow/payer-une-commande.arazzo.yaml")) {
         return new String(stream.readAllBytes(), StandardCharsets.UTF_8);
      }
   }
}
