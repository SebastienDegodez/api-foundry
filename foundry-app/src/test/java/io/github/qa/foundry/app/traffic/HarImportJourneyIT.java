package io.github.qa.foundry.app.traffic;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * Story « Importer un fichier HAR comme trafic » in a browser (E2.17; PRD §19,
 * Sources, zone 3): Claire of payments-team reads that she must mask her
 * credentials before exporting, drops pastry-session.har with an authorization
 * header and is told which header to mask, then drops the sanitized one: 18
 * exchanges added, 6 requests ignored, the listener's report and the candidates
 * of API Pastry HAR follow. The screenshots land in {@code target/screenshots}.
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = HarImportSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class HarImportJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-03 — Données sensibles refusées: the message names the header to mask
   @Test
   @Order(1)
   void AC03_claireIsToldWhichHeaderToMaskAndNothingIsKept() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(claire, "en");
         assertThat(page.locator("#har-masking")).containsText("Authorization, Cookie, Set-Cookie");

         importing(page, HarImportSources.SESSION_WITH_TOKEN);

         assertThat(page.locator("#refusal")).containsText("mask the header authorization");
         assertThat(page.locator("#har-report")).hasCount(0);
         assertThat(page.locator("#reception-report"))
               .hasText("0 exchanges · 0 spans ignored · 0 incomplete · kept 7 days");
         screenshot(page, "sources-har-refused");
      }
   }

   // AC-01 — Import d'un HAR; AC-02 — Hôtes hors périmètre ignorés
   @Test
   @Order(2)
   void AC01_AC02_claireImportsTheSessionAndSeesItsReportAndCandidates() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(claire, "en");

         importing(page, HarImportSources.SESSION);

         assertThat(page.locator("#har-report")).hasText("18 exchanges added · 6 requests ignored · 0 incomplete");
         assertThat(page.locator("#refusal")).isEmpty();
         assertThat(page.locator("#reception-report"))
               .hasText("18 exchanges · 0 spans ignored · 0 incomplete · kept 7 days");
         page.locator("#candidates-filter").selectOption("all");
         assertThat(page.locator("#traffic-candidates .candidate")
               .filter(new Locator.FilterOptions().setHasText("API Pastry HAR 2.0")).locator(".count"))
               .hasText("18 candidates on 1 operation");
         screenshot(page, "sources-har-import");
      }
   }

   // E1.21: the import in French
   @Test
   @Order(3)
   void theHarImportSpeaksFrench() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(claire, "fr");
         assertThat(page.getByRole(AriaRole.HEADING, new Page.GetByRoleOptions().setName("Importer un fichier HAR")))
               .isVisible();

         importing(page, HarImportSources.SESSION_WITH_TOKEN);
         assertThat(page.locator("#refusal")).containsText("masquez l'en-tête authorization");

         importing(page, HarImportSources.SESSION);
         assertThat(page.locator("#har-report")).hasText("18 échanges ajoutés · 6 requêtes ignorées · 0 incomplets");
         screenshot(page, "sources-har-import-fr");
      }
   }

   private static void importing(Page page, String resource) {
      page.locator("#har-file").setInputFiles(ReferenceDatasets.path(resource));
      page.locator("#har-import button[type=submit]").click();
   }

   private Page sourcesScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Sources")).click();
      return page;
   }
}
