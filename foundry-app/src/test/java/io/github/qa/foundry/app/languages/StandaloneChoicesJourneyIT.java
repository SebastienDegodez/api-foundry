package io.github.qa.foundry.app.languages;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.microsoft.playwright.Browser;
import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.Request;
import com.microsoft.playwright.options.ColorScheme;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import java.nio.file.Path;
import java.util.List;
import java.util.concurrent.CopyOnWriteArrayList;
import org.junit.jupiter.api.Test;

/**
 * Foundry standalone (E5.6, §11 Langues; PO 2026-12-04): with no Microcks
 * around it, Claire chooses the language and the colours, Paper or Deep Ink, in
 * the Foundry shell (index.html), which passes them to the element through its
 * {@code lang} and {@code theme} attributes; the element offers no choice of
 * its own. The colours follow the system until she chooses, her browser keeps
 * both choices across a reload, and the element asks for its labels once per
 * language. Inside Microcks, both are Microcks' own
 * ({@code MicrocksModuleJourneyIT}).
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
         List<Request> labels = labelRequests(page);
               "overview");
         page.navigate(index.toString());
         Locator foundry = page.locator("microcks-foundry");
         assertThat(page.locator("#team-space")).containsText("Team space");
         assertEquals(1, labels.size(), "the element asks for its labels once");
         assertThat(foundry.locator("#language")).hasCount(0);
         assertThat(foundry.locator("#theme")).hasCount(0);
         assertThat(foundry).hasAttribute("lang", "en");
         assertThat(foundry).hasAttribute("theme", "paper");
         assertThat(page.getByLabel("Colours")).hasValue("paper");
         assertThat(foundry).hasCSS("background-color", PAPER_PAGE);
         assertThat(page.locator("html")).hasAttribute("data-theme", "paper");
         screenshot(page, "standalone-light-en");

         page.getByLabel("Colours").selectOption("deep-ink");
         assertThat(foundry).hasAttribute("theme", "deep-ink");
         assertThat(foundry).hasCSS("background-color", DEEP_INK_PAGE);
         assertThat(page.locator("html")).hasAttribute("data-theme", "deep-ink");
         screenshot(page, "standalone-dark-en");
         labels.clear();
         page.getByLabel("Language").selectOption("fr");
         assertThat(page.getByLabel("Couleurs")).hasValue("deep-ink");
         assertThat(page.locator("html")).hasAttribute("lang", "fr");
         assertThat(foundry).hasAttribute("lang", "fr");
         assertThat(page.locator("#team-space")).containsText("Espace d'équipe");
         assertThat(foundry.locator(".foundry")).hasAttribute("lang", "fr");
         page.waitForTimeout(500);
         assertEquals(1, labels.size(), "one change of language, one request for the labels");

         labels.clear();
         page.reload();

         assertThat(page.getByLabel("Langue")).hasValue("fr");
         assertThat(page.getByLabel("Couleurs")).hasValue("deep-ink");
         assertThat(foundry).hasCSS("background-color", DEEP_INK_PAGE);
         assertThat(page.locator("#team-space")).containsText("Espace d'équipe");
         assertThat(foundry).hasAttribute("lang", "fr");
         page.waitForTimeout(500);
         assertEquals(1, labels.size(), "the remembered language, asked for once");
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
         assertThat(page.locator("microcks-foundry")).hasAttribute("theme", "deep-ink");
      }
   }

   // A host that gives the element its lang attribute is followed at once,
   // whatever the page or the browser speak
   @Test
   void theElementFollowsTheLangAttributeItIsGiven() {
      try (BrowserContext claires = browser(ColorScheme.LIGHT)) {
         Page page = claires.newPage();
         page.navigate(index.toString());
         assertThat(page.locator("#team-space")).containsText("Team space");

         page.evaluate("document.querySelector('microcks-foundry').setAttribute('lang', 'fr')");

         assertThat(page.locator("#team-space")).containsText("Espace d'équipe");
         assertThat(page.locator("html")).hasAttribute("lang", "en");
      }
   }

   private static List<Request> labelRequests(Page page) {
      List<Request> labels = new CopyOnWriteArrayList<>();
      page.onRequest(request -> {
         if (request.url().endsWith("/api/messages")) {
            labels.add(request);
         }
      });
      return labels;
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
