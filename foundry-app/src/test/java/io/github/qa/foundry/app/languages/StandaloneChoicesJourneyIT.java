package io.github.qa.foundry.app.languages;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

import com.microsoft.playwright.Browser;
import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.ColorScheme;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;

/**
 * Foundry standalone (E5.6, §11 Langues; PO 2026-12-04): with no Microcks
 * around it, Claire chooses the language and the colours, Paper or Deep Ink, in
 * the element itself; the colours follow the system until she chooses, and her
 * browser keeps both choices across a reload. Inside Microcks, both are
 * Microcks' own ({@code MicrocksModuleJourneyIT}).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class StandaloneChoicesJourneyIT {
   private static final Path SCREENSHOTS = Path.of("target", "screenshots");
   private static final String PAPER_PAGE = "rgb(245, 247, 251)";
   private static final String DEEP_INK_PAGE = "rgb(38, 49, 64)";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Test
   void claireChoosesColoursAndLanguageAndHerBrowserKeepsThem() {
      try (BrowserContext claires = browser(ColorScheme.LIGHT)) {
         Page page = claires.newPage();
         page.navigate(index.toString());
         Locator foundry = page.locator("microcks-foundry");
         assertThat(page.getByLabel("Colours")).hasValue("paper");
         assertThat(foundry).hasCSS("background-color", PAPER_PAGE);
         assertThat(page.locator("html")).hasAttribute("data-theme", "paper");
         screenshot(page, "standalone-light-en");

         page.getByLabel("Colours").selectOption("deep-ink");
         assertThat(foundry).hasCSS("background-color", DEEP_INK_PAGE);
         assertThat(page.locator("html")).hasAttribute("data-theme", "deep-ink");
         screenshot(page, "standalone-dark-en");
         page.getByLabel("Language").selectOption("fr");
         assertThat(page.getByLabel("Couleurs")).hasValue("deep-ink");
         assertThat(page.locator("html")).hasAttribute("lang", "fr");

         page.reload();

         assertThat(page.getByLabel("Langue")).hasValue("fr");
         assertThat(page.getByLabel("Couleurs")).hasValue("deep-ink");
         assertThat(foundry).hasCSS("background-color", DEEP_INK_PAGE);
         assertThat(page.locator("#team-space")).containsText("Espace d'équipe");
         screenshot(page, "standalone-dark-fr");
         page.getByLabel("Couleurs").selectOption("paper");
         assertThat(foundry).hasCSS("background-color", PAPER_PAGE);
         screenshot(page, "standalone-light-fr");
      }
   }

   @Test
   void untilClaireChoosesTheColoursFollowTheSystem() {
      try (BrowserContext claires = browser(ColorScheme.DARK)) {
         Page page = claires.newPage();
         page.navigate(index.toString());

         assertThat(page.getByLabel("Colours")).hasValue("deep-ink");
         assertThat(page.locator("microcks-foundry")).hasCSS("background-color", DEEP_INK_PAGE);
         assertThat(page.getByLabel("Language")).hasValue("en");
      }
   }

   // A browser of Claire's own: her choices stay in it, not in the shared one.
   private BrowserContext browser(ColorScheme system) {
      return context.browser().newContext(
            new Browser.NewContextOptions().setViewportSize(1280, 900).setLocale("en-US").setColorScheme(system));
   }

   private static void screenshot(Page page, String name) {
      page.screenshot(new Page.ScreenshotOptions().setPath(SCREENSHOTS.resolve(name + ".png")).setFullPage(true));
   }
}
