package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;

/**
 * The follow-up of the divergences between Order API 1.3 and its traffic (E2.6,
 * E2.10, E2.13; FR-206, FR-210, FR-213), through the HTTP resource, with real
 * Microcks in a container ({@link FieldDivergencesSources}): follow-up-team's
 * Collector exports the 40 creations of the field divergences, its
 * {@code .foundry/config.yaml} leaves {@code header-not-declared} aside; the
 * decisions land in the journal file, the contract read in Microcks is patched
 * by the YAML editor, and the service of the test proposal is the one Microcks'
 * {@code /api/services} gives. The Gherkin scenarios run at the use-case level
 * in foundry-application (divergence-follow-up.feature). Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = FieldDivergencesSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "follow-up-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class DivergenceFollowUpApiIT {
   static final String TOKEN = "fdy_f0ll0wupf0ll0wupf0ll0w";
   private static final String CREATE = "followUps.findAll { it.divergence.apiName == 'Order API' && "
         + "it.divergence.operation == 'POST /orders' }";

   @Inject
   OtlpReceiver receiver;

   @ConfigProperty(name = "foundry.decisions.directory")
   Path decisions;

   @BeforeAll
   void theCollectorExportsTheCreations() throws IOException {
      Files.deleteIfExists(decisions.resolve("follow-up-team").resolve("divergence-decisions.jsonl"));
      FieldDivergencesSources.exported(receiver.port(), TOKEN);
   }

   // AC-04 — the default mode, alert then PR by hand: one alert per divergence
   // whose rule is not ignored, no pull request, nothing fails
   @Test
   void AC04_eachDivergenceFollowsTheModeAndTheRulesOfTheTeam() {
      given().get("/api/traffic/divergences/follow-ups").then().statusCode(200)
            .body("mode", equalTo("alert-pr-on-demand")).body("update", equalTo("documented-only"))
            .body("rules.collect { it.rule + ' ' + it.treatment }", hasItem("header-not-declared ignore"))
            .body(CREATE + ".collect { it.divergence.field + ' ' + it.treatment + ' ' + it.alert + ' ' + "
                  + "it.pullRequest }",
                  equalTo(List.of("customer.email require-decision true on-demand", "x-request-id ignore false none",
                        "status require-decision true on-demand")))
            .body("alerts", equalTo(2));
   }

   // AC-01 — the contract is outdated on SHIPPED: the preview adds it to the
   // enumeration of the contract Microcks holds, which Foundry never writes
   @Test
   void AC01_theContractOutdatedOnShippedIsPreviewedWithShippedAdded() {
      given().contentType(ContentType.JSON)
            .body(decision("201", "body", "status", "value-outside-enum", "contract-outdated"))
            .post("/api/traffic/divergences/decisions").then().statusCode(200)
            .body("choice", equalTo("contract-outdated")).body("decider", equalTo("ines"));

      given().queryParam("api", "Order API").queryParam("version", "1.3")
            .get("/api/traffic/divergences/contract-update").then().statusCode(200)
            .body("diff.findAll { it.kind == 'ADDED' }.text", hasItem(containsString("- SHIPPED")))
            .body("corrections.collect { it.rule + ' ' + it.outcome }", hasItem("value-outside-enum corrected"))
            .body("deliverable", equalTo(false));
   }

   // E1.15: a contract update opens only the patch previewed, named by its
   // digest; a request naming none is malformed
   @Test
   void aContractUpdateRequestNamingNoDigestIsMalformed() {
      given().queryParam("api", "Order API").queryParam("version", "1.3")
            .post("/api/traffic/divergences/contract-update/pull-request").then().statusCode(400)
            .body("reason", equalTo("PreviewDigestMissing"));
   }

   // AC-03 — the implementation is suspect on customer.email: Foundry proposes
   // the Microcks test of the operation, the service Microcks gives, and runs
   // nothing
   @Test
   void AC03_theImplementationSuspectProposesTheMicrocksTestOfTheOperation() {
      given().contentType(ContentType.JSON)
            .body(decision("request", "body", "customer.email", "required-field-absent", "implementation-suspect"))
            .post("/api/traffic/divergences/decisions").then().statusCode(200)
            .body("choice", equalTo("implementation-suspect"));

      String service = JsonPath
            .from(given().baseUri(FieldDivergencesSources.microcks().getHttpEndpoint()).get("/api/services").then()
                  .statusCode(200).extract().asString())
            .getString("find { it.name == 'Order API' && it.version == '1.3' }.id");
      JsonPath proposal = given().queryParam("api", "Order API").queryParam("version", "1.3")
            .queryParam("operation", "POST /orders").get("/api/traffic/divergences/test-proposal").then()
            .statusCode(200).extract().jsonPath();
      assertEquals(List.of(service, "/tests/create?service=" + service, false), List.of(proposal.getString("service"),
            proposal.getString("address"), proposal.getBoolean("contractChanged")));
   }

   // E2.10 — a choice that is none of the three is refused, nothing is written
   @Test
   void anUnknownChoiceIsRefused() {
      given().contentType(ContentType.JSON)
            .body(decision("201", "body", "status", "value-outside-enum", "merge-anyway"))
            .post("/api/traffic/divergences/decisions").then().statusCode(400)
            .body("reason", equalTo("DivergenceChoiceUnknown")).body(not(containsString("merge-anyway")));
   }

   // §11 Isolation: another team space sees no divergence of this traffic and
   // decides none
   @Test
   @TestSecurity(user = "karim", roles = "shop-team")
   void anotherTeamSpaceDecidesNoDivergenceOfThisTraffic() {
      given().contentType(ContentType.JSON)
            .body(decision("201", "body", "status", "value-outside-enum", "contract-outdated"))
            .post("/api/traffic/divergences/decisions").then().statusCode(404)
            .body("reason", equalTo("DivergenceNotFound"));
      given().queryParam("api", "Order API").queryParam("version", "1.3").queryParam("operation", "POST /orders")
            .get("/api/traffic/divergences/test-proposal").then().statusCode(404)
            .body("reason", equalTo("DivergenceNotFound"));
   }

   private static Map<String, String> decision(String part, String location, String field, String rule, String choice) {
      return Map.of("apiName", "Order API", "apiVersion", "1.3", "operation", "POST /orders", "part", part, "location",
            location, "field", field, "rule", rule, "choice", choice);
   }
}
