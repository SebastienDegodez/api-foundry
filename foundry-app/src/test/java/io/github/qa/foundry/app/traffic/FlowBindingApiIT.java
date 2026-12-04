package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.nullValue;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.github.GitHubSimulation;
import io.github.qa.foundry.app.traffic.OtlpExports.ServerCall;
import io.github.qa.foundry.app.traffic.OtlpExports.ServiceCalls;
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
 * Each observed flow bound to its contract, and only the primary source changed
 * (E2.4; FR-204), through the HTTP resources, with real Microcks in a container
 * ({@link FlowBindingSources}) and GitHub simulated by Microcks
 * ({@link GitHubSimulation}): the OTLP receiver reads the {@code service.name}
 * of each resource of a real protobuf export; Microcks gives the label
 * {@code foundry.service-name} that Order API 1.3's APIMetadata sets;
 * binding-team's {@code .foundry/mappings.yaml} binds checkout-svc to Payment
 * API 2.1 and its {@code config.yaml} designates Microcks primary. The Gherkin
 * scenarios run at the use-case level in foundry-application
 * (flow-binding.feature). Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = FlowBindingSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "binding-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class FlowBindingApiIT {
   private static final String LONG_NAME = "svc-" + "x".repeat(300);

   @Inject
   OtlpReceiver receiver;

   @BeforeAll
   void theCollectorExportsItsFlows() {
      assertEquals(200, OtlpExports
            .export(receiver.port(), OtlpExports.BINDING_TOKEN, OtlpExports.export(List.of(
                  new ServiceCalls("orders-svc", "",
                        List.of(new ServerCall("GET", "/orders/A-1", 200, "{\"orderId\":\"A-1\",\"status\":\"PAID\"}"),
                              new ServerCall("GET", "/orders/A-2", 200, "{\"orderId\":\"A-2\",\"status\":\"PAID\"}"))),
                  new ServiceCalls("payment-api", "", List.of(new ServerCall("GET", "/payments/P-9", 200, "{}"))),
                  new ServiceCalls("checkout-svc", "", List.of(new ServerCall("GET", "/payments/P-10", 200, "{}"))),
                  new ServiceCalls("basket-svc", "", List.of(new ServerCall("POST", "/baskets", 201, "{}"))),
                  new ServiceCalls("loyalty-svc", "loyalty.preprod.local",
                        List.of(new ServerCall("GET", "/points/L-7", 200, "{}"),
                              new ServerCall("GET", "/points/L-8", 200, "{}"))),
                  new ServiceCalls(LONG_NAME, "", List.of(new ServerCall("GET", "/orders/A-3", 200, "{}"))))))
            .statusCode());
   }

   // AC-01 — service.name = API name; AC-02 — the APIMetadata label in
   // Microcks, the mapping line of the team; AC-04 — unmatched traffic with its
   // host; §11 Isolation — a mapping line naming another team's API binds
   // nothing; §11 Données — a service.name of 300 characters names no flow
   @Test
   void AC01_AC02_AC04_eachFlowIsBoundToItsContractOrListedUnmatched() {
      JsonPath bindings = given().get("/api/traffic/bindings").then().statusCode(200)
            .body("apis.find { it.apiName == 'Order API' }.apiVersion", equalTo("1.3"))
            .body("apis.find { it.apiName == 'Order API' }.correspondences.collect { it.rule + ':' + it.name }",
                  contains("service-name:order-api", "microcks-label:orders-svc"))
            .body("apis.find { it.apiName == 'Order API' }.flows.collect { it.service + ' ' + it.rule + ' ' + "
                  + "it.exchanges }", contains("orders-svc microcks-label 2"))
            .body("apis.find { it.apiName == 'Payment API' }.flows.collect { it.service + ' ' + it.rule + ' ' + "
                  + "it.exchanges }", contains("payment-api service-name 1", "checkout-svc team-mapping 1"))
            .body("apis.apiName", not(hasItem("Shop API")))
            .body("unmatched.collect { it.service + ' ' + it.host + ' ' + it.exchanges }",
                  contains("basket-svc null 1", "loyalty-svc loyalty.preprod.local 2"))
            .body("unlisted", equalTo(0)).body("unreached", contains()).extract().jsonPath();
      assertEquals(2, bindings.getList("unmatched").size(), "the unnamed exchange of a too long name is no flow");
   }

   // AC-03 — Microcks designated primary: the repository's copy is only
   // compared, its correction refused before any forge is asked, the Microcks
   // copy previewed
   @Test
   void AC03_onlyThePrimarySourceIsCorrectedAndTheSecondaryIsCompared() {
      JsonPath audit = given().post("/api/audits").then().statusCode(200)
            .body("contracts.find { it.key == 'git:openapi.yaml' }.role", equalTo("secondary"))
            .body("contracts.find { it.key == 'microcks:Order API-1.3.yaml' }.role", equalTo("primary")).extract()
            .jsonPath();
      assertEquals("git:openapi.yaml",
            audit.getString("contracts.find { it.apiName == 'Order API' && it.source == 'git' }.key"));

      given().get("/api/contracts/sources").then().statusCode(200)
            .body("apis.find { it.apiName == 'Order API' }.primary.key", equalTo("microcks:Order API-1.3.yaml"))
            .body("apis.find { it.apiName == 'Order API' }.secondary.key", equalTo("git:openapi.yaml"))
            .body("apis.find { it.apiName == 'Payment API' }.secondary", nullValue())
            .body("apis.find { it.apiName == 'Payment API' }.comparison", equalTo("not-compared"))
            .body("apis.apiName", not(hasItem("Shop API")));

      long callsBefore = GitHubSimulation.settledCalls();
      given().queryParam("contract", "git:openapi.yaml").get("/api/audits/correction").then().statusCode(409)
            .body("reason", equalTo("ContractIsSecondarySource"))
            .body("message", equalTo("git:openapi.yaml is a secondary source: Foundry compares it with its primary "
                  + "source microcks:Order API-1.3.yaml and never changes it"));
      given().header("Accept-Language", "fr").queryParam("contract", "git:openapi.yaml").queryParam("digest", "any")
            .post("/api/audits/correction/pull-request").then().statusCode(409)
            .body("reason", equalTo("ContractIsSecondarySource"));
      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");

      given().queryParam("contract", "microcks:Order API-1.3.yaml").get("/api/audits/correction").then().statusCode(200)
            .body("source", equalTo("microcks")).body("path", equalTo("Order API-1.3.yaml"))
            .body("corrections[0].citation", equalTo("audit.references v1"))
            .body("corrections[0].correction", equalTo("#/components/schemas/Address"))
            .body("deliverable", equalTo(false));
      given().queryParam("contract", "microcks:Order API-1.3.yaml").post("/api/audits/correction/pull-request").then()
            .statusCode(409).body("reason", equalTo("ContractNotInRepository"));
   }

   // §11 Isolation: another team space sees none of these flows
   @Test
   @TestSecurity(user = "karim", roles = "shop-team")
   void anotherTeamSpaceSeesNoneOfTheseFlows() {
      given().get("/api/traffic/bindings").then().statusCode(200).body("unmatched", contains())
            .body("apis.collect { it.flows.size() }.sum()", equalTo(0));
   }
}
