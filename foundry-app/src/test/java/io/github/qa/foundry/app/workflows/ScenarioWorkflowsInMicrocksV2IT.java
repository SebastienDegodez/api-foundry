package io.github.qa.foundry.app.workflows;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.shared.MicrocksV2;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import org.junit.jupiter.api.Tag;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;
import org.junit.jupiter.api.condition.EnabledIfSystemProperty;

/**
 * The workflow Foundry builds from the Gherkin scenario « Payer une commande »
 * (E3.1, E1.10), imported into a Microcks v2 and played through its mocks:
 * Microcks links its source description to the imported Order API 1.3, finds
 * the operation of each of its 4 steps, declares it runnable, then verifies a
 * session of mock calls against its steps, data passing and success criteria.
 * Microcks 1.16 imports no Arazzo document, so {@link ScenarioWorkflowsApiIT}
 * checks the structure alone.
 *
 * <p>
 * Disabled until Microcks v2 is released ({@link MicrocksV2}): run it with
 * {@code -Dfoundry.microcks-v2.image=<image>}. Once an official image exists,
 * it becomes the default and the condition goes.
 */
@QuarkusTest
@Tag("microcks-v2")
@EnabledIfSystemProperty(named = MicrocksV2.IMAGE_PROPERTY, matches = ".+", disabledReason = MicrocksV2.DISABLED_REASON)
@TestSecurity(user = "claire", roles = "journeys-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class ScenarioWorkflowsInMicrocksV2IT {
   private static final String DATASET = "reference/arazzo-order-flow/";
   private static final String FEATURE = "features/order-flow.feature";
   private static final String WORKFLOW = "payer-une-commande";
   private static final String FILE = "payer-une-commande.arazzo.yaml";

   private final MicrocksV2 microcks = MicrocksV2.shared();
   private String imported;

   // The workflow of « Payer une commande » is runnable in Microcks: its 4 steps
   // find their operations in Order API 1.3
   @Test
   void theWorkflowOfPayerUneCommandeIsRunnableInMicrocks() throws Exception {
      microcks.importContract(CorrelatedExports.resource(DATASET + "order-api-1.3.yaml").toFile());

      JsonPath analysis = microcks.analyse(foundryDocument(), FILE, OrderJourneyInMicrocks.ORDER_API);

      assertEquals(List.of(WORKFLOW), analysis.getList("workflowIds"), analysis.prettify());
      assertEquals(List.of(4, 0), List.of(analysis.getInt("sources[0].foundOperationCount"),
            analysis.getInt("sources[0].unresolvedStepCount")));
      assertEquals(Boolean.TRUE, analysis.get("checks[0].runnable"), analysis.prettify());
      assertEquals(List.of(), analysis.getList("checks[0].reasons"));
   }

   // Paying an order through the mocks, as the workflow says, passes its 4 steps:
   // the order created by the first step is the one paid, then read
   @Test
   void payingAnOrderThroughTheMocksPassesTheFourStepsOfTheWorkflow() throws Exception {
      String session = microcks.openSession(importedDocument(), WORKFLOW);

      new OrderJourneyInMicrocks(microcks, session).payTheOrderAndReadIt();

      JsonPath verdict = microcks.verify(session);
      assertEquals("SUCCESS", verdict.getString("status"), verdict.prettify());
      assertEquals(List.of("createOrder", "payOrder", "getOrder", "getPayment"), verdict.getList("steps.stepId"));
      assertEquals(OrderJourneyInMicrocks.FOUR_PASSED_STEPS, verdict.getList("steps.status"));
      assertEquals(List.of("ORD-104233", "PAY-5531"),
            List.of(verdict.getString("steps[0].outputs.orderId"), verdict.getString("steps[1].outputs.paymentId")));
   }

   // A session that stops after creating the order does not pass the workflow
   @Test
   void aSessionThatStopsAfterCreatingTheOrderFailsTheWorkflow() throws Exception {
      String session = microcks.openSession(importedDocument(), WORKFLOW);

      new OrderJourneyInMicrocks(microcks, session).createTheOrder();

      JsonPath verdict = microcks.verify(session);
      assertEquals("FAILURE", verdict.getString("status"), verdict.prettify());
      assertEquals(List.of("PASSED", "FAILED", "FAILED", "FAILED"), verdict.getList("steps.status"));
   }

   /** The document, imported once for the class. */
   private String importedDocument() throws Exception {
      if (imported == null) {
         microcks.importContract(CorrelatedExports.resource(DATASET + "order-api-1.3.yaml").toFile());
         JsonPath document = microcks.importDocument(foundryDocument(), FILE, OrderJourneyInMicrocks.ORDER_API);
         assertEquals(Boolean.TRUE, document.get("workflows[0].status.runnable"), document.prettify());
         imported = document.getString("id");
      }
      return imported;
   }

   /** The document Foundry builds from « Payer une commande ». */
   private static String foundryDocument() {
      try {
         byte[] feature = Files.readString(CorrelatedExports.resource(DATASET + FEATURE), StandardCharsets.UTF_8)
               .getBytes(StandardCharsets.UTF_8);
         return given().header("Accept-Language", "en").accept(ContentType.JSON)
               .multiPart("contract", CorrelatedExports.resource(DATASET + "order-api-1.3.yaml").toFile(),
                     "application/yaml")
               .multiPart("features", FEATURE, feature, "text/plain").multiPart("featurePaths", FEATURE).when()
               .post("/api/workflows/scenarios").then().statusCode(200).extract()
               .path("workflows.workflows.find { it.workflowId == '" + WORKFLOW + "' }.document");
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
