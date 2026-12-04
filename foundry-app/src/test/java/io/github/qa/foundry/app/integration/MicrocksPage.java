package io.github.qa.foundry.app.integration;

import com.microsoft.playwright.Browser;
import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Download;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.review.ReviewScreen;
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
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Sign In")).click();
      page.waitForURL(MicrocksHost.microcks() + "/**");
      page.locator(".nav-pf-vertical .list-group-item").first().waitFor();
      return new MicrocksPage(page);
   }

   /**
    * Claire opens Foundry from Microcks' navigation. Microcks' page gets the
    * extension Foundry ships, {@code component/microcks-extension.js}, as the
    * reverse proxy of an installation adds it to Microcks' index.html.
    */
   Locator openFoundry(String foundry) {
      if (page.locator("#microcks-foundry-entry").count() == 0) {
         page.addScriptTag(
               new Page.AddScriptTagOptions().setUrl(foundry + "/component/microcks-extension.js").setType("module"));
      }
      page.locator(".nav-pf-vertical a", new Page.LocatorOptions().setHasText("Foundry")).click();
      return page.locator("microcks-foundry");
   }

   /**
    * Claire works in Foundry without leaving Microcks: she generates the examples
    * of API Pastry 2.0, accepts the nominal read of a pastry and goes back to the
    * overview.
    */
   static void reviewOneExample(Locator foundry) {
      foundry.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Generate").setExact(true)).click();
      foundry.getByLabel("Contract", new Locator.GetByLabelOptions().setExact(true))
            .setInputFiles(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT));
      foundry.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Generate examples")).click();
      ReviewScreen.row(foundry.page(), "GET /pastry/{name}", "nominal")
            .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accept").setExact(true)).click();
      foundry.locator("#items .verdict").first().waitFor();
      foundry.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Overview").setExact(true)).click();
   }

   /**
    * Claire generates the examples of API Pastry 2.0 again, accepts them all,
    * approves the proposal and downloads its ZIP, still inside Microcks.
    */
   static Download approveAndDownload(Locator foundry) {
      Page page = foundry.page();
      foundry.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Generate").setExact(true)).click();
      foundry.getByLabel("Contract", new Locator.GetByLabelOptions().setExact(true))
            .setInputFiles(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT));
      foundry.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Generate examples")).click();
      Locator accept = foundry.getByRole(AriaRole.BUTTON,
            new Locator.GetByRoleOptions().setName("Accept").setExact(true));
      accept.first().waitFor();
      while (accept.count() > 0) {
         int before = accept.count();
         accept.first().click();
         com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat(accept).hasCount(before - 1);
      }
      foundry.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Approve")).click();
      return page.waitForDownload(
            () -> foundry.getByRole(AriaRole.LINK, new Locator.GetByRoleOptions().setName("Download ZIP")).click());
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
}
