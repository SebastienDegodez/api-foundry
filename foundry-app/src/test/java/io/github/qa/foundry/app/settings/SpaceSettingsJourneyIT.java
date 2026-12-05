package io.github.qa.foundry.app.settings;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

import com.microsoft.playwright.Browser;
import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import com.microsoft.playwright.options.ColorScheme;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.github.GitHubSimulation;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;

/**
 * Story « Régler sorties, langue, rétention et Microcks de l'espace » in a
 * browser (PRD §19 Settings zones 1 to 6, §10): Claire opens the Settings
 * screen of the standalone page, reads the outputs, the language, the retention
 * and the Microcks of her space, changes the retention and opens the pull
 * request in GitHub simulated by Microcks. Theme and language are set through
 * the pickers of the shell; the screenshots land in {@code target/screenshots}.
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = MicrocksHolder.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-qa-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class SpaceSettingsJourneyIT {
   private static final Path SCREENSHOTS = Path.of("target", "screenshots");

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Zones 3 à 6 affichées, light and dark, English and French through
   // the pickers of the shell
   @Test
   void AC01_claireReadsTheOutputsLanguageRetentionAndMicrocksOfHerSpace() {
      try (BrowserContext claires = browser()) {
         Page page = settingsScreen(claires);
         Locator outputs = zone(page, "Outputs");
         assertThat(outputs.getByLabel("GitHub pull requests")).isChecked();
         assertThat(outputs.getByLabel("ZIP of APIExamples")).isChecked();
         assertThat(outputs.getByLabel("Azure DevOps pull requests")).not().isChecked();
         assertThat(outputs.getByLabel("Target repository")).hasValue("payments/order-api");
         Locator language = zone(page, "Language");
         assertThat(language.getByLabel("Pull requests and reports for this space")).hasValue("fr");
         Locator retention = zone(page, "Retention");
         assertThat(retention.getByLabel("Keep received traffic for")).hasValue("7");
         Locator microcks = zone(page, "Microcks");
         assertThat(microcks.getByLabel("Microcks URL")).hasValue(MicrocksHolder.microcks().getHttpEndpoint());
         assertThat(microcks.getByLabel("Service account")).hasValue("foundry-reader");
         assertThat(microcks.locator("#microcks-status")).hasText("Reachable");
         zoneTwoLoaded(page);
         screenshot(page, "space-settings-light-en");

         page.locator("#theme").selectOption("deep-ink");
         screenshot(page, "space-settings-dark-en");
         page.locator("#language").selectOption("fr");
         assertThat(zone(page, "Rétention").getByLabel("Conserver le trafic reçu")).hasValue("7");
         assertThat(zone(page, "Langue").getByLabel("PR et rapports de cet espace")).hasValue("fr");
         screenshot(page, "space-settings-dark-fr");
         page.locator("#theme").selectOption("paper");
         screenshot(page, "space-settings-light-fr");
      }
   }

   // AC-02 — Changement en PR: 7 → 14 days, Save previews the pull request of
   // config.yaml, Claire opens it
   @Test
   void AC02_claireChangesTheRetentionAndOpensThePullRequestOfTheTeamConfiguration() {
      try (BrowserContext claires = browser()) {
         Page page = settingsScreen(claires);
         zoneTwoLoaded(page);
         zone(page, "Retention").getByLabel("Keep received traffic for").fill("14");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Save")).click();

         Locator preview = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview"));
         assertThat(preview.locator(".file code")).hasText(".foundry/config.yaml");
         assertThat(preview.locator("#settings-diff .added"))
               .hasText(new String[]{"+ traffic:", "+   retentionDays: 14"});
         assertThat(preview.locator("#settings-diff .removed")).hasCount(0);
         assertThat(preview.getByLabel("Title")).hasValue("Modifier .foundry/config.yaml");
         screenshot(page, "space-settings-preview");
         preview.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Open PR on GitHub")).click();

         assertThat(preview.getByRole(AriaRole.LINK,
               new Locator.GetByRoleOptions().setName("https://github.com/payments/order-api/pull/43"))).isVisible();
         screenshot(page, "space-settings-pull-request");
      }
   }

   // AC-03 — Valeur refusée: 45 days refused naming the bound, no preview
   @Test
   void AC03_aRetentionOutOfBoundsIsRefusedNamingTheBound() {
      try (BrowserContext claires = browser()) {
         Page page = settingsScreen(claires);
         zoneTwoLoaded(page);
         zone(page, "Retention").getByLabel("Keep received traffic for").fill("45");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Save")).click();

         assertThat(zone(page, "Retention").locator(".refused"))
               .hasText("retention of 45 days refused: at most 30 days");
         assertThat(page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview")))
               .hasCount(0);
         screenshot(page, "space-settings-retention-refused");
      }
   }

   // Example 3 — Microcks injoignable: zone 6 says so, the other zones show
   // their values
   @Test
   void anUnreachableMicrocksIsShownInZone6WithoutHoldingTheOtherZonesBack() {
      try (BrowserContext claires = browser()) {
         MicrocksHolder.pause();
         try {
            Page page = settingsScreen(claires);
            assertThat(zone(page, "Microcks").locator("#microcks-status")).hasText("Unreachable");
            assertThat(zone(page, "Retention").getByLabel("Keep received traffic for")).hasValue("7");
            assertThat(zone(page, "Language").getByLabel("Pull requests and reports for this space")).hasValue("fr");
            screenshot(page, "space-settings-microcks-unreachable");
         } finally {
            MicrocksHolder.resume();
         }
      }
   }

   private Page settingsScreen(BrowserContext browser) {
      Page page = browser.newPage();
      page.navigate(index + "#settings");
      assertThat(page.getByRole(AriaRole.HEADING, new Page.GetByRoleOptions().setName("Settings").setLevel(2)))
            .isVisible();
      return page;
   }

   // Zone 2 reads the divergence handling of the space; the screenshots wait for
   // it.
   private static void zoneTwoLoaded(Page page) {
      assertThat(zone(page, "Divergence handling").getByRole(AriaRole.RADIO)).hasCount(3);
   }

   private static Locator zone(Page page, String name) {
      return page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName(name).setExact(true));
   }

   private BrowserContext browser() {
      return context.browser().newContext(new Browser.NewContextOptions().setViewportSize(1280, 1100).setLocale("en-US")
            .setColorScheme(ColorScheme.LIGHT));
   }

   private static void screenshot(Page page, String name) {
      page.screenshot(new Page.ScreenshotOptions().setPath(SCREENSHOTS.resolve(name + ".png")).setFullPage(true));
   }
}
