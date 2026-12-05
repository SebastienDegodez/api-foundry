package io.github.qa.foundry.app.ownership;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.assertions.LocatorAssertions;
import com.microsoft.playwright.options.SelectOption;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.Test;

/**
 * An API of unknown owner on Foundry's own page (API ownership rule, fail
 * closed, PRD §19 Générer): Claims API 0.9, whose importer's last import failed
 * in a real Microcks ({@link UnlinkedImporterSources}), is listed under « All
 * APIs » only, marked « owner unknown », with why and its generation disabled;
 * language and colours are set through the page's own pickers. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = UnlinkedImporterSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ApiOwnerUnknownJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Test
   void anApiOfUnknownOwnerIsReadOnlyWithWhyInBothLanguagesAndColours() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = ines.newPage();
         page.navigate(index + "#generate");
         page.getByLabel("Language").selectOption("en");
         page.getByLabel("Colours").selectOption("paper");
         Locator apis = page.locator("#microcks-api option");
         assertThat(apis).not().containsText(new String[]{"Claims API 0.9 · owner unknown"},
               new LocatorAssertions.ContainsTextOptions().setTimeout(30_000));
         page.locator("#microcks-filter").selectOption("all");
         page.locator("#microcks-api").selectOption(new SelectOption().setLabel("Claims API 0.9 · owner unknown"));
         assertThat(page.locator("#api-ownership")).hasText("Claims API 0.9 has no known owner: the last import of"
               + " its Microcks importer failed. You can read it; no team changes it until the importer imports it"
               + " again.");
         assertThat(page.locator("#generate")).isDisabled();
         screenshot(page, "api-owner-unknown-light-en");
         page.getByLabel("Colours").selectOption("deep-ink");
         assertThat(page.locator("html")).hasAttribute("data-theme", "deep-ink");
         screenshot(page, "api-owner-unknown-dark-en");

         page.getByLabel("Language").selectOption("fr");
         assertThat(page.locator("#microcks-api option:checked")).hasText("Claims API 0.9 · propriétaire inconnu");
         assertThat(page.locator("#api-ownership")).hasText("Claims API 0.9 n'a pas de propriétaire connu : le"
               + " dernier import de son importeur Microcks a échoué. Vous pouvez la lire ; aucune équipe ne la"
               + " modifie avant que l'importeur l'importe de nouveau.");
         screenshot(page, "api-owner-unknown-dark-fr");
         page.getByLabel("Couleurs").selectOption("paper");
         assertThat(page.locator("html")).hasAttribute("data-theme", "paper");
         screenshot(page, "api-owner-unknown-light-fr");
      }
   }
}
