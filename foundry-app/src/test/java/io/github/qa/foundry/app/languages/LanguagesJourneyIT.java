package io.github.qa.foundry.app.languages;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.Test;

/**
 * AC-01 (FR-121) in a browser: the web page's top bar offers French and
 * English; the page, its labels and the explanations it shows follow the
 * language its user chose, and keep it on the next visit. English until a
 * person chooses.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class LanguagesJourneyIT {

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // S2_Claire et Karim lisent le même message chacun dans sa langue — in a
   // browser
   @Test
   void S2_claireReadsThePageInFrenchAndKarimInEnglish() {
      Page claire = context.newPage();
      claire.navigate(index + "#generate");
      claire.getByLabel("Language").selectOption("fr");
      assertThat(claire.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Générer les exemples")))
            .isVisible();
      claire.reload();
      assertThat(claire.locator("html")).hasAttribute("lang", "fr");
      claire.getByLabel("Contrat", new Page.GetByLabelOptions().setExact(true))
            .setInputFiles(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT));
      claire.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Générer les exemples")).click();
      claire.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Approuver")).click();
      // Three nominal examples and, since story #10, the declared 404 of reading a
      // pastry.
      assertThat(claire.getByRole(AriaRole.ALERT)).hasText("4 exemples en attente");

      try (BrowserContext karimsBrowser = context.browser().newContext()) {
         Page karim = karimsBrowser.newPage();
         karim.navigate(index + "#generate");
         assertThat(karim.locator("html")).hasAttribute("lang", "en");
         assertThat(karim.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")))
               .isVisible();
      }
   }
}
