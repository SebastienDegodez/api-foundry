package io.github.qa.foundry.app.traffic;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Download;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.io.IOException;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * Story « Consolider un OpenAPI depuis le trafic » in a browser (E2.4; PRD §19,
 * Générer, zone 1, « Contract from traffic »): once orders-team's Collector
 * exported orders-svc ({@link ContractFromTrafficSources}) and Karim confirmed
 * its path patterns, he picks « Contract from traffic » on the Generate screen,
 * picks orders-svc, previews the consolidated OpenAPI (required and optional
 * fields with their counts, the type conflict of {@code quantity} flagged with
 * both types, the checks) and downloads it. The screenshots land in
 * {@code target/screenshots}.
 */
@QuarkusTest
@QuarkusTestResource(value = ContractFromTrafficSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "orders-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ContractFromTrafficJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   @BeforeEach
   void theCollectorExportedOrdersSvcAndKarimConfirmedItsPatterns() {
      ContractFromTrafficSources.exported(receiver.port());
      List.of("/orders", "/orders/{orderId}", "/orders/history")
            .forEach(pattern -> given().contentType("application/json").body(Map.of("pattern", pattern))
                  .post("/api/traffic/path-patterns/confirmation").then().statusCode(200));
   }

   // AC-01, AC-02, AC-03 on the Generate screen, zone 1: preview, then download
   @Test
   void AC01_AC02_AC03_karimPreviewsThenDownloadsTheContractOfOrdersSvc() throws IOException {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = generateScreen(karim, "en");
         page.getByRole(AriaRole.RADIO, new Page.GetByRoleOptions().setName("Contract from traffic").setExact(true))
               .check();
         assertThat(page.locator("#traffic-flow option")).containsText(new String[]{"orders-svc"});
         page.locator("#traffic-flow").selectOption("orders-svc");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Preview changes")).click();

         Locator post = page.locator("#traffic-contract .operation[data-operation='POST /orders']");
         assertThat(post.locator(".calls")).hasText("43 calls");
         assertThat(post.locator("tr[data-field='request customer.id'] .presence")).hasText("Required · 40/40");
         assertThat(post.locator("tr[data-field='request customer.email'] .presence")).hasText("Optional · 37/40");
         assertThat(post.locator("tr[data-field='request quantity'] .conflict"))
               .hasText("Type conflict, not decided: integer 38 · string 2");
         assertThat(page.locator("#traffic-contract .operation .path"))
               .hasText(new String[]{"/orders", "/orders/{orderId}", "/orders/history"});
         assertThat(page.locator("#traffic-contract-checks [data-check='openapi-valid']")).containsText("Passed");
         assertThat(page.locator("#traffic-contract-document")).containsText("openapi: 3.1.0");
         assertThat(page.locator("#traffic-contract-unread [data-unread='name']")).hasText(
               "4 members never named: their names read as values (emails, ids, keys) or are seen in one object only");
         screenshot(page, "generate-contract-from-traffic");

         Download download = page.waitForDownload(
               () -> page.getByRole(AriaRole.LINK, new Page.GetByRoleOptions().setName("Download OpenAPI")).click());
         assertEquals("orders-svc.openapi.yaml", download.suggestedFilename());
         String file = Files.readString(download.path(), StandardCharsets.UTF_8);
         assertTrue(file.startsWith("openapi: 3.1.0"), file);
      }
   }

   // E1.21: the zone in French
   @Test
   void theZoneSpeaksFrench() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = generateScreen(karim, "fr");
         page.getByRole(AriaRole.RADIO, new Page.GetByRoleOptions().setName("Contrat depuis le trafic").setExact(true))
               .check();
         page.locator("#traffic-flow").selectOption("orders-svc");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Prévisualiser les changements")).click();
         Locator post = page.locator("#traffic-contract .operation[data-operation='POST /orders']");
         assertThat(post.locator("tr[data-field='request customer.email'] .presence")).hasText("Facultatif · 37/40");
         assertThat(post.locator("tr[data-field='request quantity'] .conflict"))
               .hasText("Conflit de type, non tranché : integer 38 · string 2");
         screenshot(page, "generate-contract-from-traffic-fr");
      }
   }

   private Page generateScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON,
            new Page.GetByRoleOptions().setName(language.equals("fr") ? "Générer" : "Generate").setExact(true)).click();
      return page;
   }
}
