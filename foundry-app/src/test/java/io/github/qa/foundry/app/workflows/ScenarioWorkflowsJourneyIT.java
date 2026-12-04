package io.github.qa.foundry.app.workflows;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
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
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.io.IOException;
import java.net.URISyntaxException;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;

/**
 * Story « Obtenir un workflow Arazzo cohérent depuis un scénario Gherkin » in a
 * browser (E3.1 to E3.4; PRD §19, Workflows): Claire builds from Gherkin with
 * the reference Order API 1.3 and {@code order-flow.feature}, sees the two
 * documents (zone 2), the four steps of « Payer une commande » with the
 * identifier each gives and takes and its criteria (zone 3), the flagged step
 * of « Annuler une commande payée », previews the document and its checks, then
 * downloads it. The screenshots land in {@code target/screenshots}.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "journeys-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ScenarioWorkflowsJourneyIT {
   private static final String DATASET = "reference/arazzo-order-flow/";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 to AC-04 on the Workflows screen: build, read, preview, download
   @Test
   void claireBuildsReadsPreviewsThenDownloadsTheWorkflowOfPayerUneCommande() throws IOException {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = workflowsScreen(claire, "en");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Build from Gherkin")).click();
         page.locator("#workflow-contract").setInputFiles(resource(DATASET + "order-api-1.3.yaml"));
         page.locator("#workflow-features").setInputFiles(resource(DATASET + "features/order-flow.feature"));
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Build the workflows")).click();

         Locator documents = page.locator("#workflow-documents tbody tr");
         assertThat(documents.locator(".name"))
               .hasText(new String[]{"Payer une commande", "Annuler une commande payée"});
         assertThat(documents.locator(".status")).hasText(new String[]{"✓ Valid", "! Not built"});
         assertThat(documents.nth(0)).hasAttribute("aria-selected", "true");
         assertThat(page.locator("#workflow-documents tbody tr .selected")).hasCount(1);
         assertThat(documents.nth(0).locator(".selected")).hasCount(1);
         assertThat(page.locator("#structure-validated")).hasText("Structure validated by Foundry");
         Locator steps = page.locator("#workflow-detail .step");
         assertThat(steps.locator(".operation")).hasText(new String[]{"POST /orders", "POST /orders/{orderId}/payments",
               "GET /orders/{orderId}", "GET /payments/{paymentId}"});
         assertThat(steps.nth(0).locator(".output")).hasText("$response.body#/id → orderId");
         assertThat(steps.nth(2).locator(".input")).hasText("uses orderId from createOrder");
         assertThat(steps.nth(2).locator(".criteria"))
               .hasText("Success criteria: $statusCode == 200 && $response.body#/status == 'PAID'");
         assertThat(page.locator("#download-workflow")).isDisabled();
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Preview").setExact(true)).click();
         assertThat(page.locator("#workflow-checks [data-check='arazzo-1.1'] .outcome")).hasText("Passed");
         assertThat(page.locator("#workflow-document")).containsText("arazzo: 1.1.0");
         screenshot(page, "workflows-payer-une-commande");

         Download download = page.waitForDownload(() -> page.locator("#download-workflow").click());
         assertEquals("payer-une-commande.arazzo.yaml", download.suggestedFilename());
         String file = Files.readString(download.path(), StandardCharsets.UTF_8);
         assertTrue(file.startsWith("arazzo: 1.1.0"), file);

         documents.nth(1).locator("button.document").click();
         assertThat(documents.nth(1)).hasAttribute("aria-selected", "true");
         assertThat(documents.nth(0)).hasAttribute("aria-selected", "false");
         assertThat(documents.nth(1).locator(".selected")).hasCount(1);
         assertThat(page.locator("#workflow-documents tbody tr .selected")).hasCount(1);
         assertThat(page.locator("#workflow-detail .flag"))
               .hasText("! No operation of the contract for this step DELETE /orders/{orderId}");
         assertThat(page.locator("#preview-workflow")).hasCount(0);
         screenshot(page, "workflows-annuler-une-commande");
      }
   }

   // E1.21: the screen in French
   @Test
   void theScreenSpeaksFrench() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = workflowsScreen(claire, "fr");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Construire depuis Gherkin")).click();
         page.locator("#workflow-contract").setInputFiles(resource(DATASET + "order-api-1.3.yaml"));
         page.locator("#workflow-features").setInputFiles(resource(DATASET + "features/order-flow.feature"));
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Construire les workflows")).click();
         assertThat(page.locator("#structure-validated")).hasText("Structure validée par Foundry");
         assertThat(page.locator("#workflow-documents tbody tr .status"))
               .hasText(new String[]{"✓ Valide", "! Non construit"});
         screenshot(page, "workflows-fr");
      }
   }

   private Page workflowsScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Workflows").setExact(true)).click();
      return page;
   }

   private static Path resource(String name) {
      try {
         return Path.of(ScenarioWorkflowsJourneyIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
