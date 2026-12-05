package io.github.qa.foundry.app.traffic;

import static org.junit.jupiter.api.Assertions.assertTrue;
import java.net.URL;
import io.quarkus.test.common.http.TestHTTPResource;
import io.github.qa.foundry.app.shared.FoundryCliRun;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.containsString;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import java.util.List;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;

/**
 * Field-level divergences between Order API 1.3 and its traffic (E2.9, E2.10,
 * E2.11; FR-209, FR-211), through the HTTP resource, with real Microcks in a
 * container ({@link FieldDivergencesSources}): the OTLP receiver reads the
 * {@code trace_id} and the bodies of a real protobuf export; Microcks gives the
 * contract, its declared {@code Location} header, and the label that binds
 * orders-svc to it; the contract is read by swagger-parser. The Gherkin
 * scenarios run at the use-case level in foundry-application
 * (field-divergences.feature). Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = FieldDivergencesSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "divergence-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class FieldDivergencesApiIT {
   @TestHTTPResource("/")
   URL index;

   private static final String CREATE = "apis.find { it.apiName == 'Order API' }.operations.find { it.operation == "
         + "'POST /orders' }";

   @Inject
   OtlpReceiver receiver;

   @BeforeAll
   void theCollectorExportsTheCreations() {
      FieldDivergencesSources.exported(receiver.port());
   }

   // AC-01 — customer.email absent in 37 of 40 calls, breaking, with traces;
   // AC-02 — SHIPPED outside the enumeration, named with its calls, level
   // error; AC-03 — x-request-id undeclared, non-breaking, info; the declared
   // Location header and GET /orders/{orderId}, never called, are not reported
   @Test
   void AC01_AC02_AC03_eachDivergenceIsClassifiedWithItsProportionAndItsEvidence() {
      JsonPath divergences = given().get("/api/traffic/divergences").then().statusCode(200)
            .body("algorithm", equalTo("diff.classifier v1"))
            .body("rules.collect { it.rule + ' ' + it.impact + ' ' + it.level }",
                  contains("required-field-absent breaking error", "value-outside-type breaking error",
                        "value-outside-enum breaking error", "value-outside-bounds breaking error",
                        "status-not-declared non-breaking warning", "header-not-declared non-breaking info",
                        "field-not-declared non-breaking info"))
            .body("apis.find { it.apiName == 'Order API' }.apiVersion", equalTo("1.3"))
            .body("apis.find { it.apiName == 'Order API' }.source", equalTo("microcks"))
            .body("apis.find { it.apiName == 'Order API' }.operations.operation", contains("POST /orders"))
            .body(CREATE + ".calls", equalTo(40)).body(CREATE + ".impact", equalTo("breaking"))
            .body(CREATE + ".divergences.collect { it.part + ' ' + it.location + ' ' + it.field + ' ' + it.rule + ' ' "
                  + "+ it.impact + ' ' + it.level + ' ' + it.calls + '/' + it.of }",
                  contains("request body customer.email required-field-absent breaking error 37/40",
                        "201 header x-request-id header-not-declared non-breaking info 40/40",
                        "201 body status value-outside-enum breaking error 12/40"))
            .body("unreached", empty()).extract().jsonPath();

      String email = CREATE + ".divergences.find { it.field == 'customer.email' }";
      assertEquals(List.of(FieldDivergencesSources.trace(1), FieldDivergencesSources.trace(2),
            FieldDivergencesSources.trace(3)), divergences.getList(email + ".evidence"));
      assertEquals(34, divergences.getInt(email + ".unlistedEvidence"));
      assertEquals(List.of(true, "string", "email"), List.of(divergences.getBoolean(email + ".declared.required"),
            divergences.getString(email + ".declared.type"), divergences.getString(email + ".declared.format")));
      String status = CREATE + ".divergences.find { it.field == 'status' }";
      assertEquals(List.of("\"SHIPPED\" 12"),
            divergences.getList(status + ".values.collect { it.value + ' ' + it.calls }"));
      assertEquals(List.of("\"PENDING\"", "\"PAID\""), divergences.getList(status + ".declared.enumeration"));
   }

   // §11 Données: no header value, no body, no credential leaves the comparison
   @Test
   void noHeaderValueNorCredentialLeavesTheComparison() {
      given().get("/api/traffic/divergences").then().statusCode(200).body(not(containsString("secret-of-ines")))
            .body(not(containsString("req-1"))).body(not(containsString("lea.durand")));
   }

   // §11 Isolation: another team space sees no divergence of this traffic
   @Test
   @TestSecurity(user = "karim", roles = "shop-team")
   void anotherTeamSpaceSeesNoDivergence() {
      given().get("/api/traffic/divergences").then().statusCode(200).body("apis", empty()).body("algorithm",
            equalTo("diff.classifier v1"));
   }

   // E5.4: the CLI lists the same divergences and ends with 2, so a pipeline
   // stops on them; another API, or a team space without traffic, ends with 0
   @Test
   void theCliListsTheDivergencesOfAnApiAndEndsWithTwo() {
      FoundryCliRun found = FoundryCliRun.of(index, "divergences", "--api", "Order API:1.3");
      FoundryCliRun inFrench = FoundryCliRun.of(index, "divergences", "--lang", "fr");
      FoundryCliRun other = FoundryCliRun.of(index, "divergences", "--api", "Claims API:0.9");

      assertEquals(2, found.exitCode(), found.errors());
      assertTrue(found.output().startsWith("Order API 1.3 (microcks: "), found.output());
      assertTrue(found.output().contains("  POST /orders: 40 calls, breaking\n"), found.output());
      assertTrue(
            found.output().contains("    request body customer.email  required-field-absent  breaking error  37/40\n"),
            found.output());
      assertTrue(found.output().contains("    201 body status  value-outside-enum  breaking error  12/40\n"),
            found.output());
      assertTrue(found.output().endsWith("3 divergences: the contracts and their traffic differ.\n"), found.output());
      assertEquals(2, inFrench.exitCode(), inFrench.errors());
      assertTrue(inFrench.output().contains("3 écarts : les contrats et leur trafic diffèrent."), inFrench.output());
      assertEquals(0, other.exitCode(), other.errors());
      assertEquals("No divergence between the contracts and their traffic.\n", other.output());
   }

}
