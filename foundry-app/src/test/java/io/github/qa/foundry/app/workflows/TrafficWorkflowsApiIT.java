package io.github.qa.foundry.app.workflows;

import java.io.IOException;
import org.junit.jupiter.api.io.TempDir;
import java.nio.file.Path;
import java.nio.file.Files;
import java.net.URL;
import io.quarkus.test.common.http.TestHTTPResource;
import io.github.qa.foundry.app.shared.FoundryCliRun;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.traffic.OtlpReceiver;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.specification.RequestSpecification;
import static io.github.qa.foundry.app.workflows.CorrelatedExports.CONTRACT;
import static io.github.qa.foundry.app.workflows.CorrelatedExports.JOURNEY;
import jakarta.inject.Inject;
import java.util.List;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;

/**
 * The workflows built from the journeys a team's traffic correlates (E3.1, §14
 * H9), through the HTTP resource with the real adapters: the OTLP receiver
 * keeps the 18 sessions of the correlation team, each correlated by its own
 * {@code x-correlation-id}, their calls interleaved; the reference Order API
 * 1.3 is read by swagger-parser, the document written in YAML and validated by
 * the Arazzo JSON schema. The Gherkin scenarios run at the use-case level in
 * foundry-application (traffic-workflows.feature).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "correlation-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class TrafficWorkflowsApiIT {
   @TestHTTPResource("/")
   URL index;

   private static final String TOKEN = "fdy_c0rr3l4t10nc0rr3l4t10n";
   private static final int SESSIONS = 18;
   private static final String WORKFLOW = "workflows.workflows[0]";

   @Inject
   OtlpReceiver receiver;

   private boolean exported;

   /**
    * Once, before the first test of the class: the correlation team's Collector
    * exports the 18 sessions, and the test waits until they are kept.
    */
   @BeforeEach
   void theTeamObservedEighteenSessions() throws InterruptedException {
      if (!exported) {
         new CorrelatedExports(receiver.port(), TOKEN).sessions(1, SESSIONS, true, JOURNEY);
         exported = true;
      }
   }

   // Walking skeleton of S1_Claire obtient le workflow de la séquence que
   // suivent 18 sessions corrélées par x-correlation-id — AC-01
   @Test
   void S1_eighteenSessionsCorrelatedByTheirHeaderGiveTheWorkflowOfTheirSequence() {
      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();

      assertEquals("arazzo/traffic-createorder.arazzo.yaml", answer.getString(WORKFLOW + ".workflow.file"),
            answer.prettify());
      assertEquals(JOURNEY, answer.getList(WORKFLOW + ".workflow.steps.operation"));
      assertEquals(List.of("x-correlation-id", SESSIONS, false),
            List.of(answer.getString(WORKFLOW + ".journey.correlation"), answer.getInt(WORKFLOW + ".journey.sessions"),
                  answer.getBoolean(WORKFLOW + ".journey.review")));
      assertEquals(List.of("passed"),
            answer.getList("deliveries[0].checks.checks.findAll { it.check == 'arazzo-1.1' }.outcome"));
   }

   // S3, the download: the file is the previewed document, without any value
   // of the traffic — AC-03
   @Test
   void S3_theDownloadedFileIsThePreviewedDocumentWithoutAnyValueOfTheTraffic() {
      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();

      String content = upload().multiPart("workflow", "traffic-createorder")
            .multiPart("previewed", answer.getString("deliveries[0].digest")).when().post("/api/workflows/traffic/file")
            .then().statusCode(200)
            .header("Content-Disposition", equalTo("attachment; filename=\"traffic-createorder.arazzo.yaml\""))
            .extract().asString();
      assertEquals(answer.getString(WORKFLOW + ".workflow.document"), content);
      assertTrue(!content.contains("c0ffee") && !content.contains("ORD-7") && !content.contains("PAY-9"), content);
   }

   @Test
   void aCorrelationHeaderThatIsNoHeaderNameIsRefused() {
      given().multiPart("contract", CorrelatedExports.resource(CONTRACT).toFile(), "application/yaml")
            .multiPart("header", "x correlation: id").multiPart("traceFallback", "true").accept(ContentType.JSON).when()
            .post("/api/workflows/traffic").then().statusCode(400).body("reason", equalTo("CorrelationHeaderInvalid"));
   }

   private static io.restassured.response.Response build(RequestSpecification request) {
      return request.accept(ContentType.JSON).when().post("/api/workflows/traffic");
   }

   private static RequestSpecification upload() {
      return given().header("Accept-Language", "en")
            .multiPart("contract", CorrelatedExports.resource(CONTRACT).toFile(), "application/yaml")
            .multiPart("header", "x-correlation-id").multiPart("traceFallback", "true");
   }

   // E5.4: the CLI previews the same workflow with its checks and writes the
   // previewed document
   @Test
   void theCliBuildsTheWorkflowOfTheTrafficAndWritesThePreviewedDocument(@TempDir Path workspace) throws IOException {
      String document = build(upload()).then().statusCode(200).extract().path(WORKFLOW + ".workflow.document");

      FoundryCliRun run = FoundryCliRun.of(index, "workflows", "--from-traffic", "--contract",
            CorrelatedExports.resource(CONTRACT).toString(), "--output-directory", workspace.toString());

      assertEquals(0, run.exitCode(), run.errors());
      assertTrue(run.output().startsWith("traffic-createorder  (x-correlation-id, 18 sessions, "), run.output());
      assertTrue(run.output().contains("Arazzo workflows valid : passed"), run.output());
      assertEquals(document, Files.readString(workspace.resolve("arazzo/traffic-createorder.arazzo.yaml")));
   }

}
