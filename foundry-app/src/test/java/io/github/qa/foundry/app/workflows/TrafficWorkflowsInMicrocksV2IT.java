package io.github.qa.foundry.app.workflows;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.shared.MicrocksV2;
import io.github.qa.foundry.app.traffic.OtlpReceiver;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import org.junit.jupiter.api.Tag;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.condition.EnabledIfSystemProperty;

/**
 * The workflow Foundry builds from the journey 18 correlated sessions follow
 * (E3.1, §14 H9), imported into a Microcks v2 and played through its mocks. The
 * document carries no value of the traffic, so Microcks verifies it with the
 * examples of Order API 1.3. Microcks 1.16 imports no Arazzo document, so
 * {@link TrafficWorkflowsApiIT} checks the structure alone.
 *
 * <p>
 * Its own team space keeps its sessions apart from those
 * {@link TrafficWorkflowsApiIT} exports. Disabled until Microcks v2 is released
 * ({@link MicrocksV2}).
 */
@QuarkusTest
@Tag("microcks-v2")
@EnabledIfSystemProperty(named = MicrocksV2.IMAGE_PROPERTY, matches = ".+", disabledReason = MicrocksV2.DISABLED_REASON)
@TestSecurity(user = "claire", roles = "microcks-v2-traffic-team")
class TrafficWorkflowsInMicrocksV2IT {
   private static final String TOKEN = "fdy_m1cr0cksv2m1cr0cksv2";

   @Inject
   OtlpReceiver receiver;

   // Paying an order through the mocks passes each step of the workflow 18
   // correlated sessions follow
   @Test
   void theWorkflowBuiltFromTrafficPassesInMicrocks() throws Exception {
      MicrocksV2 microcks = MicrocksV2.shared();
      microcks.importContract(CorrelatedExports.resource(CorrelatedExports.CONTRACT).toFile());
      new CorrelatedExports(receiver.port(), TOKEN).sessions(1, 18, true, CorrelatedExports.JOURNEY);
      JsonPath built = given().header("Accept-Language", "en").accept(ContentType.JSON)
            .multiPart("contract", CorrelatedExports.resource(CorrelatedExports.CONTRACT).toFile(), "application/yaml")
            .multiPart("header", "x-correlation-id").multiPart("traceFallback", "true").when()
            .post("/api/workflows/traffic").then().statusCode(200).extract().jsonPath();
      JsonPath document = microcks.importDocument(built.getString("workflows.workflows[0].workflow.document"),
            "traffic-createorder.arazzo.yaml", OrderJourneyInMicrocks.ORDER_API);
      assertEquals(Boolean.TRUE, document.get("workflows[0].status.runnable"), document.prettify());
      String session = microcks.openSession(document.getString("id"), "traffic-createorder");

      new OrderJourneyInMicrocks(microcks, session).payTheOrderAndReadIt();

      JsonPath verdict = microcks.verify(session);
      assertEquals("SUCCESS", verdict.getString("status"), verdict.prettify());
      assertEquals(OrderJourneyInMicrocks.FOUR_PASSED_STEPS, verdict.getList("steps.status"));
   }
}
