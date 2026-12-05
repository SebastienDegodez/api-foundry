package io.github.qa.foundry.app.traffic;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.github.GitHubSimulation;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.github.qa.foundry.app.traffic.OtlpExports.ServerCall;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.net.URL;
import java.util.Collections;
import java.util.List;
import java.util.Map;
import java.util.stream.Stream;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * Story « Confirmer les paramètres de chemin nommés » end to end (E2.8, E2.12;
 * PRD §19, Sources, zone 2): audit-team's Collector exports calls to Order API
 * 1.3, which Microcks and the team's repository hold (GitHub simulated by
 * Microcks), and to a cart service no contract describes; Inès opens the
 * Sources screen of {@code <microcks-foundry>}, reads the patterns named after
 * the contract and after the segment before, confirms one and corrects
 * {@code /orders/history} into a fixed path; the calls that follow to it are no
 * longer grouped under the contract's template. The screenshots land in
 * {@code target/screenshots}. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = PathPatternSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class PathPatternsJourneyIT {
   private static final List<ServerCall> CALLS = List.of(
         new ServerCall("GET", "/orders/C-1042", 200, "{\"orderId\":\"C-1042\",\"status\":\"PAID\"}"),
         new ServerCall("GET", "/orders/C-1099", 200, "{\"orderId\":\"C-1099\",\"status\":\"SHIPPED\"}"),
         new ServerCall("GET", "/orders/history", 200, "[{\"orderId\":\"C-1042\"}]"),
         new ServerCall("GET", "/carts/7f3a", 200, "{\"cartId\":\"7f3a\"}"),
         new ServerCall("GET", "/carts/9b2c", 200, "{\"cartId\":\"9b2c\"}"));
   private static final ServerCall HISTORY = new ServerCall("GET", "/orders/history", 200, "[]");
   private static boolean exported;

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   // AC-01, AC-03 — Nom repris du contrat, jamais de nom générique (FR-208)
   @Test
   @Order(1)
   void AC01_AC03_inesReadsThePatternsNamedAfterTheContractAndTheSegmentBefore() throws InterruptedException {
      export(CALLS);
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(ines, "en");

         Locator orders = pattern(page, "/orders/{id}");
         assertThat(orders.locator(".origin")).hasText("{id} contract Order API 1.3");
         assertThat(orders.locator(".calls")).hasText("3");
         assertThat(orders.locator(".status")).hasText("To confirm");
         Locator carts = pattern(page, "/carts/{cartId}");
         assertThat(carts.locator(".origin")).hasText("{cartId} segment before: carts");
         assertThat(page.locator("#path-patterns .algorithm")).hasText("Named by path.naming v2");
         assertThat(page.locator("#path-decisions")).hasText("No decision yet.");
         screenshot(page, "sources-path-patterns");

         Page french = sourcesScreen(ines, "fr");
         assertThat(pattern(french, "/carts/{cartId}").locator(".origin"))
               .hasText("{cartId} segment précédent : carts");
         assertThat(pattern(french, "/orders/{id}").locator(".status")).hasText("À confirmer");
         screenshot(french, "sources-path-patterns-fr");
      }
   }

   // AC-02 — La correction s'applique ensuite (FR-212)
   @Test
   @Order(2)
   void AC02_inesConfirmsACartPatternAndKeepsOrdersHistoryFixedForTheCallsThatFollow() throws InterruptedException {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(ines, "en");
         pattern(page, "/carts/{cartId}")
               .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Confirm /carts/{cartId}")).click();
         assertThat(pattern(page, "/carts/{cartId}").locator(".status")).hasText("Confirmed");

         pattern(page, "/orders/{id}")
               .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Correct /orders/{id}")).click();
         assertThat(page.getByLabel("Corrected pattern of /orders/{id}")).isFocused();
         page.getByLabel("Corrected pattern of /orders/{id}").fill("/orders/history");
         screenshot(page, "sources-path-pattern-correction");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Save the correction")).click();

         assertThat(pattern(page, "/orders/history").locator(".status")).hasText("Corrected");
         assertThat(pattern(page, "/orders/history").getByRole(AriaRole.BUTTON)).hasCount(0);
         assertThat(pattern(page, "/orders/{id}").getByRole(AriaRole.BUTTON,
               new Locator.GetByRoleOptions().setName("Correct /orders/{id}"))).isFocused();
         assertThat(pattern(page, "/orders/{id}").locator(".calls")).hasText("2");
         assertThat(page.locator("#path-decisions li").first())
               .containsText("ines corrected /orders/{id} into /orders/history");
      }

      export(Collections.nCopies(8, HISTORY));
      given().get("/api/traffic/path-patterns").then().statusCode(200)
            .body("patterns.find { it.pattern == '/orders/history' }.calls", equalTo(9))
            .body("patterns.find { it.pattern == '/orders/history' }.status", equalTo("corrected"))
            .body("patterns.find { it.pattern == '/orders/{id}' }.calls", equalTo(2))
            .body("decisions[0].decider", equalTo("ines")).body("hidden", equalTo(0))
            .body("unreached.size()", equalTo(0));
      given().contentType("application/json").body(Map.of("pattern", "/carts/{cartId}"))
            .post("/api/traffic/path-patterns/confirmation").then().statusCode(200)
            .body("decisions.size()", equalTo(2));
      // /orders/history is no candidate; C-1042 and C-1099 are one class (E2.16)
      given().get("/api/traffic/candidates").then().statusCode(200)
            .body("apis.find { it.apiName == 'Order API' }.candidates", equalTo(1));
      // that one candidate stands for C-1042 and C-1099 only: none of the 9
      // /orders/history calls leaked into it
      given().contentType("application/json").body(Map.of("apiName", "Order API", "apiVersion", "1.3"))
            .post("/api/traffic/candidates").then().statusCode(201)
            .body("items.operation", contains("GET /orders/{id}")).body("items.observedCalls", contains(2));

      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(ines, "en");
         assertThat(pattern(page, "/orders/history").locator(".calls")).hasText("9");
         screenshot(page, "sources-path-patterns-corrected");
         Page french = sourcesScreen(ines, "fr");
         assertThat(french.locator("#path-decisions li").first())
               .containsText("ines a corrigé /orders/{id} en /orders/history");
         screenshot(french, "sources-path-patterns-corrected-fr");
      }
   }

   // Refusals: never a 500 on what a person typed (E2.12)
   @Test
   @Order(3)
   void aCorrectionThatIsNotAPatternOrChangesItsShapeOrAPatternNotObservedIsRefused() {
      Stream.of(Map.of("pattern", "/carts/{cartId}", "corrected", "carts/{cartId"),
            Map.of("pattern", "/carts/{cartId}", "corrected", "/baskets/{cartId}"),
            Map.of("pattern", "/carts/{cartId}", "corrected", "/carts/{param1}"))
            .forEach(body -> given().contentType("application/json").body(body)
                  .post("/api/traffic/path-patterns/correction").then().statusCode(400)
                  .body("message", containsString("carts/")));
      given().contentType("application/json").body(Map.of("pattern", "/payments/{id}", "corrected", "/payments/x"))
            .post("/api/traffic/path-patterns/correction").then().statusCode(404)
            .body("message", equalTo("no path pattern /payments/{id} in the traffic of this team space"));
      given().contentType("application/json").body(Map.of("pattern", "/carts/{cartId}"))
            .post("/api/traffic/path-patterns/correction").then().statusCode(400);
      given().contentType("application/json").body("{}").post("/api/traffic/path-patterns/confirmation").then()
            .statusCode(400);
      assertEquals(2,
            given().get("/api/traffic/path-patterns").then().extract().jsonPath().getList("decisions").size());
   }

   private void export(List<ServerCall> calls) throws InterruptedException {
      if (calls == CALLS && exported) {
         return;
      }
      assertEquals(200,
            OtlpExports.export(receiver.port(), OtlpExports.AUDIT_TOKEN, OtlpExports.export(calls, 0)).statusCode());
      OtlpExports.kept();
      exported = exported || calls == CALLS;
   }

   private static Locator pattern(Page page, String text) {
      return page.locator("#path-patterns tr.pattern[data-pattern='" + text + "']");
   }

   private Page sourcesScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Sources")).click();
      return page;
   }
}
