package io.github.qa.foundry.app.languages;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

import com.microsoft.playwright.Browser;
import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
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
 * Foundry standalone (PRD §19 « Foundry autonome », zones 1 and 2; E5.6):
 * Claire's space opens on its Overview, its screens in a navigation on the left
 * grouped by what they are for, the Connections panel at its foot, and a search
 * in the top bar that opens a screen from the keyboard; a link names a screen
 * to open. The language and colour pickers of the shell sit in the top bar.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class StandaloneShellJourneyIT {
   private static final Path SCREENSHOTS = Path.of("target", "screenshots");

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Test
   void claireLandsOnTheOverviewAndFindsEveryScreenInTheNavigation() {
      try (BrowserContext claires = browser(ColorScheme.LIGHT, 1440, 1000)) {
         Page page = claires.newPage();
         page.navigate(index.toString());

         Locator navigation = page.getByRole(AriaRole.NAVIGATION, new Page.GetByRoleOptions().setName("Screens"));
         assertThat(screen(page, "Overview")).hasAttribute("aria-current", "page");
         assertThat(navigation.getByRole(AriaRole.HEADING))
               .hasText(new String[]{"Build", "Check", "Configure", "Administration", "Connections"});
         assertThat(navigation.getByRole(AriaRole.BUTTON)).containsText(new String[]{"Overview", "Generate", "Review",
               "Workflows", "Contract vs traffic", "Audit", "Sources", "Context", "Settings", "AI providers"});
         assertThat(page.locator("#connection-repository")).hasText("GitHub · no repository yet");
         assertThat(page.locator("#connection-traffic")).hasText("OTLP · no traffic yet");
         screenshot(page, "standalone-shell-light-en");

         page.getByLabel("Colours").selectOption("deep-ink");
         screenshot(page, "standalone-shell-dark-en");
         page.getByLabel("Language").selectOption("fr");
         assertThat(screen(page, "Vue d'ensemble")).hasAttribute("aria-current", "page");
         assertThat(page.locator("#connections-title")).hasText("Connexions");
         screenshot(page, "standalone-shell-dark-fr");
         page.getByLabel("Couleurs").selectOption("paper");
         screenshot(page, "standalone-shell-light-fr");
      }
   }

   @Test
   void claireOpensAScreenFromTheSearchWithTheKeyboard() {
      try (BrowserContext claires = browser(ColorScheme.LIGHT, 1440, 1000)) {
         Page page = claires.newPage();
         page.navigate(index.toString());
         assertThat(screen(page, "Overview")).hasAttribute("aria-current", "page");

         page.locator("body").press("Control+k");
         Locator search = page.getByRole(AriaRole.COMBOBOX, new Page.GetByRoleOptions().setName("Search"));
         assertThat(search).isFocused();
         search.pressSequentially("aud");
         assertThat(page.locator("#search-results").getByRole(AriaRole.OPTION)).hasCount(1);
         assertThat(page.locator("#search-results").getByRole(AriaRole.OPTION)).containsText("Audit");
         screenshot(page, "standalone-shell-search");
         search.press("Enter");

         assertThat(screen(page, "Audit")).hasAttribute("aria-current", "page");
         assertThat(search).hasValue("");
         search.fill("nothing like this");
         assertThat(page.locator("#search-results").getByRole(AriaRole.OPTION)).hasText("Nothing matches");
      }
   }

   @Test
   void aLinkOpensTheScreenItNames() {
      try (BrowserContext claires = browser(ColorScheme.LIGHT, 1440, 1000)) {
         Page page = claires.newPage();
         page.navigate(index + "#sources");

         assertThat(screen(page, "Sources")).hasAttribute("aria-current", "page");
      }
   }

   @Test
   void onAPhoneTheNavigationComesUnderTheTopBar() {
      try (BrowserContext claires = browser(ColorScheme.LIGHT, 390, 844)) {
         Page page = claires.newPage();
         page.navigate(index.toString());

         assertThat(screen(page, "Overview")).hasAttribute("aria-current", "page");
         assertThat(page.getByLabel("Language")).isVisible();
         screenshot(page, "standalone-shell-phone");
      }
   }

   private static Locator screen(Page page, String name) {
      return page.getByRole(AriaRole.NAVIGATION).getByRole(AriaRole.BUTTON,
            new Locator.GetByRoleOptions().setName(name).setExact(true));
   }

   // A browser of Claire's own: her choices stay in it, not in the shared one.
   private BrowserContext browser(ColorScheme system, int width, int height) {
      return context.browser().newContext(new Browser.NewContextOptions().setViewportSize(width, height)
            .setLocale("en-US").setColorScheme(system).setDeviceScaleFactor(2));
   }

   private static void screenshot(Page page, String name) {
      page.screenshot(new Page.ScreenshotOptions().setPath(SCREENSHOTS.resolve(name + ".png")));
   }
}
