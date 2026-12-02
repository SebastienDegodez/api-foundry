package io.github.qa.foundry.app.review;

import com.microsoft.playwright.Browser;
import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import java.nio.file.Path;
import java.util.regex.Pattern;

/**
 * The Review screen of the web component {@code <microcks-foundry>} as the
 * journeys drive it (PRD §19, Revue des exemples): each example is a row of
 * {@code #items}, found by its operation and its name; the screenshots of the
 * screens land in {@code target/screenshots}, for the comparison with the
 * mock-ups of {@code docs/ui}.
 */
public final class ReviewScreen {
   static final Path SCREENSHOTS = Path.of("target", "screenshots");

   private ReviewScreen() {
   }

   /** A browser of the journey's own, the size of the mock-ups. */
   public static BrowserContext browser(Browser browser) {
      return browser.newContext(new Browser.NewContextOptions().setViewportSize(1280, 900));
   }

   /** The row of one example: its operation and its name, both exactly. */
   public static Locator row(Page page, String operation, String itemName) {
      return page.locator("#items > li")
            .filter(new Locator.FilterOptions()
                  .setHas(page.locator(".operation", new Page.LocatorOptions().setHasText(exactly(operation)))))
            .filter(new Locator.FilterOptions()
                  .setHas(page.locator(".item-name", new Page.LocatorOptions().setHasText(exactly(itemName)))));
   }

   /**
    * Exactly this text. Playwright runs the pattern as a JavaScript regular
    * expression, which knows no {@code \Q...\E} quoting: each special sign is
    * escaped one by one.
    */
   static Pattern exactly(String text) {
      return Pattern.compile("^" + text.replaceAll("[\\\\^$.|?*+()\\[\\]{}/]", "\\\\$0") + "$");
   }

   public static void screenshot(Page page, String name) {
      page.screenshot(new Page.ScreenshotOptions().setPath(SCREENSHOTS.resolve(name + ".png")).setFullPage(true));
   }
}
