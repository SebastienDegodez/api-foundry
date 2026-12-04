package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;

/**
 * The coverage of a contract by its traffic in both directions (E2.18; FR-218),
 * through the HTTP resource, with real Microcks in a container
 * ({@link ContractCoverageSources}) and a real protobuf export to the OTLP
 * receiver: Order API 1.3 read by swagger-parser from Microcks, its flow
 * order-api bound by its name. The Gherkin scenarios run at the use-case level
 * in foundry-application (contract-traffic-coverage.feature). Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = ContractCoverageSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "coverage-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class ContractCoverageApiIT {
   private static final String ORDER_API = "apis.find { it.apiName == 'Order API' && it.apiVersion == '1.3' }";

   @Inject
   OtlpReceiver receiver;

   @BeforeAll
   void theCollectorExportedTheTraffic() {
      ContractCoverageSources.exported(receiver.port());
   }

   // The window is what the receiver kept, started with the test: never 7 days
   // it did not observe (E2.10). AC-01 — size, absent from the contract, listed
   // with its calls; AC-02 —
   // /orders/{orderId}/history listed with the action propose-addition, the
   // call of a broken escape counted with it; AC-03 — DELETE never called,
   // not observed, not reported; §11 Données — access_token and sk_live_…
   // never listed, counted
   @Test
   void AC01_AC02_AC03_theCoverageOfOrderApiInBothDirections() {
      given().get("/api/traffic/coverage").then().statusCode(200).body("windowDays", equalTo(0))
            .body("windowHours", equalTo(0)).body(ORDER_API + ".calls", equalTo(10))
            .body(ORDER_API + ".source", equalTo("microcks"))
            .body(ORDER_API + ".unobserved.collect { it.operation + ' ' + it.impact }",
                  contains("DELETE /orders/{orderId} not-reported"))
            .body(ORDER_API + ".undocumented.collect { it.method + ' ' + it.pattern + ' ' + it.status + ' ' + "
                  + "it.parameters + ' ' + it.calls + ' ' + it.response + ' ' + it.action }",
                  contains("GET /orders/{orderId}/history proposed [orderId] 3 200 propose-addition"))
            .body(ORDER_API + ".parameters.collect { it.operation + ' ' + it.name + ' ' + it.calls + '/' + it.of }",
                  contains("GET /orders size 3/5"))
            .body(ORDER_API + ".omitted.collect { it.kind + ' ' + it.count }", contains("withheld-parameter 2"))
            .body("apis.size()", equalTo(1)).body("unreached", empty());
   }

   // §11 Isolation: another team space reads none of this traffic
   @Test
   @TestSecurity(user = "karim", roles = "orders-team")
   void anotherTeamSpaceReadsNoneOfThisTraffic() {
      given().get("/api/traffic/coverage").then().statusCode(200)
            .body(ORDER_API + ".unobserved.collect { it.operation }",
                  contains("GET /orders", "GET /orders/{orderId}", "DELETE /orders/{orderId}"))
            .body(ORDER_API + ".undocumented", empty()).body(ORDER_API + ".parameters", empty());
   }
}
