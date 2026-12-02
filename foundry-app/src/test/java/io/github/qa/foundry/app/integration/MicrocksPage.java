package io.github.qa.foundry.app.integration;

import com.microsoft.playwright.Browser;
import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Path;
import java.util.regex.Pattern;

/**
 * Microcks' UI as Claire uses it (E5.6): she signs in once on Microcks'
 * Keycloak, opens « Foundry » in Microcks' navigation and switches Microcks'
 * theme with its own button. The screenshots land in
 * {@code target/screenshots}, for the comparison with
 * {@code docs/ui/FoundryModule.png}.
 */
final class MicrocksPage {
   private static final Path SCREENSHOTS = Path.of("target", "screenshots");
   private static final String NAVIGATION = script("microcks-host/foundry-navigation.js");

   private final Page page;

   private MicrocksPage(Page page) {
      this.page = page;
   }

   /** A browser of Claire's own, in English, the size of the mock-ups. */
   static BrowserContext browser(Browser browser) {
      return browser.newContext(new Browser.NewContextOptions().setViewportSize(1280, 1000).setLocale("en-US"));
   }

   /** Claire signs in to Microcks, the one sign-in of the journey. */
   static MicrocksPage signedIn(Page page) {
      page.navigate(MicrocksHost.microcks());
      page.waitForURL(Pattern.compile("^http://keycloak:.*"));
      page.getByLabel("Username or email").fill(MicrocksHost.CLAIRE);
      page.getByLabel("Password", new Page.GetByLabelOptions().setExact(true)).fill(MicrocksHost.CLAIRE);
      page.getByRole(com.microsoft.playwright.options.AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Sign In"))
            .click();
      page.waitForURL(MicrocksHost.microcks() + "/**");
      page.locator(".nav-pf-vertical .list-group-item").first().waitFor();
      return new MicrocksPage(page);
   }

   /** Claire opens Foundry from Microcks' navigation. */
   Locator openFoundry(String foundry) {
      if (page.locator(".nav-pf-vertical a", new Page.LocatorOptions().setHasText("Foundry")).count() == 0) {
         page.evaluate(NAVIGATION, foundry);
      }
      page.locator(".nav-pf-vertical a", new Page.LocatorOptions().setHasText("Foundry")).click();
      return page.locator("microcks-foundry");
   }

   /** Microcks' own light / dark button, in its top bar. */
   void switchTheme() {
      page.locator("i.fa-moon-o, i.fa-sun-o").click();
   }

   Page page() {
      return page;
   }

   void screenshot(String name) {
      page.screenshot(new Page.ScreenshotOptions().setPath(SCREENSHOTS.resolve(name + ".png")).setFullPage(true));
   }

   private static String script(String resource) {
      try (InputStream in = MicrocksPage.class.getClassLoader().getResourceAsStream(resource)) {
         return new String(in.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
