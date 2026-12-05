package io.github.qa.foundry.app.languages;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.Test;

/**
 * The review of API Pastry 2.0 read in French (E1.21): the team space's
 * examples mode, the origin of each value, the technique each example cites and
 * the notices, with their heading, all come from the French message file.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class FrenchReviewJourneyIT {
   private static final String CONTRACT = "reference/api-pastry-2.0-dictionaries/api-pastry-2.0.yaml";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Test
   void theReviewOfAllFourTechniquesReadsInFrench() {
      // A browser of its own: the language Claire chooses stays in it, not in the
      // shared one other journeys open in English.
      try (BrowserContext claires = context.browser().newContext()) {
         readsTheReviewInFrench(claires.newPage());
      }
   }

   private void readsTheReviewInFrench(Page page) {
      page.navigate(index + "#generate");
      page.getByLabel("Language").selectOption("fr");
      assertThat(page.locator("#team-space"))
            .hasText("Espace d'équipe : payments-team · graine 4211 · exemples complets");

      page.getByLabel("Contrat", new Page.GetByLabelOptions().setExact(true))
            .setInputFiles(ReferenceDatasets.path(CONTRACT));
      page.getByLabel("Valeurs limites").check();
      page.getByLabel("Partitions d'équivalence").check();
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Générer les exemples")).click();

      Locator why = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pourquoi cet exemple"));
      Locator boundary = ReviewScreen.row(page, "PATCH /pastry/{name}", "boundary.values price 0.01");
      assertThat(boundary).hasCount(1);
      assertThat(boundary.locator(".technique")).hasText("Valeurs limites");
      assertThat(boundary.locator(".algorithm")).hasText("boundary.values v1");
      boundary.locator(".item-name").click();
      assertThat(why.locator(".values li").filter(new Locator.FilterOptions().setHasText("request.body.price")))
            .hasText("request.body.price = 0.01 (fixé par la technique boundary.values v1)");
      Locator getNominal = ReviewScreen.row(page, "GET /pastry/{name}", "nominal");
      assertThat(getNominal.locator(".technique")).hasText("Nominal");
      getNominal.locator(".item-name").click();
      assertThat(why.locator(".values li").filter(new Locator.FilterOptions().setHasText("request.parameters.name")))
            .hasText("request.parameters.name = \"Millefeuille\" (contrat)");
      Locator patchNominal = ReviewScreen.row(page, "PATCH /pastry/{name}", "nominal");
      assertThat(patchNominal.locator(".technique")).hasText("Nominal");
      patchNominal.locator(".item-name").click();
      assertThat(why.locator(".values li").filter(new Locator.FilterOptions().setHasText("request.body.name")))
            .containsText("(dictionnaire pastry-names.csv)");

      Locator notices = page.getByRole(AriaRole.LIST, new Page.GetByRoleOptions().setName("Avertissements"));
      assertThat(page.getByRole(AriaRole.HEADING, new Page.GetByRoleOptions().setName("Avertissements"))).isVisible();
      assertThat(notices.locator("li").first()).hasText("GET /pastry/{name} : aucune réponse d'erreur déclarée");
   }
}
