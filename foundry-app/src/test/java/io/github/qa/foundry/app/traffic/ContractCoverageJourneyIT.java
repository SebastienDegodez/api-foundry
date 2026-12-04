package io.github.qa.foundry.app.traffic;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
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
import java.net.URL;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * Story « Mesurer la couverture du contrat par le trafic » in a browser (E2.18;
 * PRD §19, Contract vs traffic, zone 3, and Overview, zone 6): once
 * coverage-team's Collector exported its traffic
 * ({@link ContractCoverageSources}), Inès reads on the Contract vs traffic
 * screen the parameter size her contract does not document with its calls, the
 * operation /orders/{orderId}/history with « Propose the addition », which
 * shows the path item to add, and the cancellation nobody called, « Not
 * observed for less than an hour » (the receiver started with the test), « Not
 * reported »; the Overview shows the same rows. The screenshots land in
 * {@code target/screenshots}. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = ContractCoverageSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "coverage-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ContractCoverageJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   @BeforeEach
   void theCollectorExportedItsTraffic() {
      ContractCoverageSources.exported(receiver.port());
   }

   // AC-01, AC-02 and AC-03 on the Contract vs traffic screen, zone 3
   @Test
   void AC01_AC02_AC03_inesReadsTheCoverageOfHerContract() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "en", "Contract vs traffic");

         Locator coverage = page.locator("#contract-coverage");
         assertThat(coverage.locator("tr[data-kind='parameter'] .finding"))
               .hasText("Undocumented query parameter size, in 3 of 5 calls");
         assertThat(coverage.locator("tr[data-kind='parameter'] .impact")).hasText("Non-breaking");
         Locator history = coverage.locator("tr[data-kind='undocumented']");
         assertThat(history.locator(".operation")).hasText("GET /orders/{orderId}/history");
         assertThat(history.locator(".finding")).hasText("Called 3 times, not in the contract");
         assertThat(coverage.locator("tr[data-kind='unobserved'] .operation")).hasText("DELETE /orders/{orderId}");
         assertThat(coverage.locator("tr[data-kind='unobserved'] .finding"))
               .hasText("Not observed for less than an hour");
         assertThat(coverage.locator("tr[data-kind='unobserved'] .impact")).hasText("Not reported");
         assertThat(coverage.locator("tr[data-kind='unobserved'] .status")).hasText("No traffic");
         assertThat(coverage.locator(".omitted"))
               .hasText("Order API 1.3: 2 parameter names that read as values or carry credentials, never shown");

         page.getByRole(AriaRole.BUTTON,
               new Page.GetByRoleOptions().setName("Propose the addition of GET /orders/{orderId}/history")).click();
         assertThat(page.locator("#addition-snippet")).hasText("paths:\n  \"/orders/{orderId}/history\":\n    get:\n"
               + "      parameters:\n        - name: \"orderId\"\n          in: path\n          required: true\n"
               + "          schema:\n            type: string\n      responses:\n        \"200\":\n"
               + "          description: Observed response");
         screenshot(page, "contract-coverage-divergences");
      }
   }

   // Overview, zone 6: the same findings, without the action
   @Test
   void theOverviewShowsTheCoverageInZoneSix() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "en", "Overview");

         Locator rows = page.locator(".contract-traffic tbody tr[data-kind]");
         assertThat(rows.locator(".finding")).hasText(new String[]{"Called 3 times, not in the contract",
               "Undocumented query parameter size, in 3 of 5 calls", "Not observed for less than an hour"});
         assertThat(page.locator(".contract-traffic tr[data-kind='unobserved'] .impact")).hasText("Not reported");
         screenshot(page, "contract-coverage-overview");
      }
   }

   // E1.21: in French
   @Test
   void theCoverageSpeaksFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "fr", "Contrat vs trafic");

         Locator coverage = page.locator("#contract-coverage");
         assertThat(coverage.locator("tr[data-kind='parameter'] .finding"))
               .hasText("Paramètre de requête non documenté size, dans 3 appels sur 5");
         assertThat(coverage.locator("tr[data-kind='undocumented'] .finding"))
               .hasText("Appelée 3 fois, absente du contrat");
         assertThat(coverage.locator("tr[data-kind='unobserved'] .finding"))
               .hasText("Non observée depuis moins d'une heure");
         assertThat(coverage.locator("tr[data-kind='unobserved'] .impact")).hasText("Non signalée");
         page.getByRole(AriaRole.BUTTON,
               new Page.GetByRoleOptions().setName("Proposer l'ajout de GET /orders/{orderId}/history")).click();
         assertThat(page.locator("#addition-snippet")).containsText("\"/orders/{orderId}/history\":");
         screenshot(page, "contract-coverage-divergences-fr");
      }
   }

   private Page screen(BrowserContext browser, String language, String tab) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName(tab)).click();
      return page;
   }
}
