package io.github.qa.foundry.app.workflows;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.shared.MicrocksV2;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import org.junit.jupiter.api.AfterAll;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Tag;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;
import org.junit.jupiter.api.condition.EnabledIfSystemProperty;
import org.junit.jupiter.api.io.TempDir;

/**
 * The examples Foundry completes for an existing Arazzo document (E3.8),
 * imported into a Microcks v2 that also imports the document: played through
 * the mocks, « Place and pay an order » fails while its two reads have no
 * example, and passes once Foundry's examples are imported. Microcks 1.16
 * imports no Arazzo document, so {@link ArazzoExamplesMicrocksIT} checks the
 * answer of each call alone.
 *
 * <p>
 * Its Order API 1.3 lacks the examples of the reads, so it runs in a Microcks
 * v2 of its own, stopped after the class. Disabled until Microcks v2 is
 * released ({@link MicrocksV2}).
 */
@QuarkusTest
@Tag("microcks-v2")
@EnabledIfSystemProperty(named = MicrocksV2.IMAGE_PROPERTY, matches = ".+", disabledReason = MicrocksV2.DISABLED_REASON)
@TestSecurity(user = "claire", roles = "journeys-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class ArazzoExamplesInMicrocksV2IT {
   private static final String DATASET = "reference/arazzo-examples/";
   private static final String CONTRACT = DATASET + "order-api-1.3.yaml";
   private static final String DOCUMENT = "place-and-pay-an-order.arazzo.yaml";
   private static final String WORKFLOW = "place-and-pay-an-order";
   /**
    * The step getOrder names its operation by path, which Foundry resolves and the
    * Microcks v2 image refuses (« Unsupported step field: operationPath »):
    * Microcks gets the same step named by its operationId.
    */
   private static final String OPERATION_PATH = "operationPath: '{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get'";

   private MicrocksV2 microcks;
   @TempDir
   Path folder;

   @BeforeAll
   void startMicrocks() {
      microcks = MicrocksV2.started();
   }

   @AfterAll
   void stopMicrocks() {
      microcks.stop();
   }

   // Paying an order fails the workflow while its reads have no example, and
   // passes its 4 steps once the examples Foundry completed are imported
   @Test
   void theExamplesFoundryCompletesMakeTheWorkflowPassInMicrocks() throws Exception {
      microcks.importContract(resource(CONTRACT));
      String written = Files.readString(resource(DATASET + DOCUMENT).toPath(), StandardCharsets.UTF_8);
      assertTrue(written.contains(OPERATION_PATH), "the step getOrder of " + DOCUMENT + " is named by its path");
      String arazzo = written.replace(OPERATION_PATH, "operationId: getOrder");
      JsonPath document = microcks.importDocument(arazzo, DOCUMENT, OrderJourneyInMicrocks.ORDER_API);
      assertEquals(Boolean.TRUE, document.get("workflows[0].status.runnable"), document.prettify());

      String before = microcks.openSession(document.getString("id"), WORKFLOW);
      new OrderJourneyInMicrocks(microcks, before).tryToPayTheOrderAndReadIt();
      JsonPath withoutExamples = microcks.verify(before);

      microcks.importExamples(foundryExamples());
      String after = microcks.openSession(document.getString("id"), WORKFLOW);
      new OrderJourneyInMicrocks(microcks, after).payTheOrderAndReadIt();
      JsonPath withExamples = microcks.verify(after);

      assertEquals(List.of("FAILURE", "SUCCESS"),
            List.of(withoutExamples.getString("status"), withExamples.getString("status")),
            withoutExamples.prettify() + withExamples.prettify());
      assertEquals(List.of("PASSED", "PASSED", "FAILED", "FAILED"), withoutExamples.getList("steps.status"));
      assertEquals(OrderJourneyInMicrocks.FOUR_PASSED_STEPS, withExamples.getList("steps.status"));
   }

   /** The APIExamples file Foundry proposes for the steps no example covers. */
   private File foundryExamples() throws Exception {
      JsonPath answer = given().header("Accept-Language", "en")
            .multiPart("contract", resource(CONTRACT), "application/yaml")
            .multiPart("arazzo", resource(DATASET + DOCUMENT), "application/yaml").when()
            .post("/api/workflows/arazzo-examples").then().statusCode(201).extract().jsonPath();
      return Files.writeString(folder.resolve(Path.of(answer.getString("proposal.files[0].path")).getFileName()),
            answer.getString("proposal.files[0].content"), StandardCharsets.UTF_8).toFile();
   }

   private static File resource(String name) {
      return CorrelatedExports.resource(name).toFile();
   }
}
