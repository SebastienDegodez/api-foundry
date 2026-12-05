package io.github.qa.foundry.app.catalogue;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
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
 * Feature « Voir algorithmes, dépôts et PR livrées » in a browser (E1.12, E5.3,
 * E1.13; PRD §19, Contexte zone 2, Sources zone 5, Vue d'ensemble zone 8): the
 * Context screen of {@code <microcks-foundry>} lists each algorithm with its
 * version and whether the team keeps it on; the Sources screen lists the
 * repositories the team names and an administrator bound to it, with their
 * forge; the Overview lists the pull requests Foundry delivered with their
 * forge, kind and state. The screenshots land in {@code target/screenshots}.
 */
@QuarkusTest
@QuarkusTestResource(value = CatalogueSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "catalogue-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class CatalogueRepositoriesDeliveriesJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Catalogue d'algorithmes
   @Test
   void AC01_theContextScreenListsEachAlgorithmWithItsVersionAndState() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = screen(karim, "en", "Context");
         Locator algorithms = page.locator("#algorithms");
         assertThat(algorithms.locator("h3")).hasText("Algorithms");
         assertThat(algorithms.locator("tbody tr")).hasCount(8);
         assertThat(algorithms.locator("tbody tr td:first-child code"))
               .hasText(new String[]{"equivalence.partitions", "boundary.values", "state.transitions",
                     "generators.format", "path.naming", "schema.inference", "diff.classifier", "traffic.dedup"});
         Locator transitions = row(algorithms, "state.transitions");
         assertThat(transitions.locator(".version")).hasText("v1");
         assertThat(transitions.locator("input[type=checkbox]")).not().isChecked();
         assertThat(transitions.locator(".state")).hasText("Off");
         assertThat(transitions.locator("td").nth(1)).containsText("One example per state");
         assertThat(row(algorithms, "path.naming").locator(".version")).hasText("v2");
         Locator boundary = row(algorithms, "boundary.values");
         assertThat(boundary.locator("input[type=checkbox]")).isChecked();
         assertThat(boundary.locator(".state")).hasText("On");
         assertThat(row(algorithms, "traffic.dedup").locator(".state")).hasText("Always on");
         assertThat(algorithms.locator("#algorithm-warnings li")).hasCount(2);
         assertThat(algorithms.locator("#algorithm-warnings li").first()).containsText("boundary.vales");
         assertThat(algorithms.locator("#algorithm-warnings li").last()).containsText("traffic.dedup");
         assertThat(page.locator("#audit-rules")).isVisible();
         screenshot(page, "catalogue-context");

         Page french = screen(karim, "fr", "Contexte");
         assertThat(french.locator("#algorithms h3")).hasText("Algorithmes");
         assertThat(row(french.locator("#algorithms"), "state.transitions").locator(".state")).hasText("Inactif");
         screenshot(french, "catalogue-context-fr");
      }
   }

   // The warnings of disabledAlgorithms are written by the page from their
   // reason: the language picked in the shell rewrites them at once
   @Test
   void theAlgorithmWarningsFollowThePickerOfTheShell() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = karim.newPage();
         page.navigate(index.toString());
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Context").setExact(true)).click();
         Locator warnings = page.locator("#algorithm-warnings li");
         assertThat(warnings).hasText(new String[]{
               "disabledAlgorithms names boundary.vales, which is no algorithm of the catalogue: nothing is switched off.",
               "disabledAlgorithms names traffic.dedup, which no technique selects: it cannot be switched off and stays on."});

         page.locator("#language").selectOption("fr");
         assertThat(warnings).hasText(new String[]{
               "disabledAlgorithms nomme boundary.vales, qui n'est aucun algorithme du catalogue : rien n'est désactivé.",
               "disabledAlgorithms nomme traffic.dedup, qu'aucune technique ne sélectionne : il ne peut pas être désactivé et reste actif."});
         screenshot(page, "catalogue-context-warnings-fr-follow-picker");
      }
   }

   // AC-02 — Dépôts: only the repository named by the team and bound by the
   // administrator is listed, with its forge
   @Test
   void AC02_theSourcesScreenListsTheRepositoriesTheTeamNamesAndTheAdministratorBound() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = screen(karim, "en", "Sources");
         Locator repositories = page.locator("#repositories");
         assertThat(repositories.locator("h3")).hasText("Repositories");
         assertThat(repositories.locator("tbody tr")).hasCount(2);
         Locator github = repositories.locator("tbody tr").filter(new Locator.FilterOptions().setHasText("GitHub"));
         assertThat(github.locator("code")).hasText("payments/order-api");
         assertThat(github.locator(".access")).containsText("Read contracts, open PRs");
         Locator azure = repositories.locator("tbody tr")
               .filter(new Locator.FilterOptions().setHasText("Azure DevOps"));
         assertThat(azure.locator("code")).hasText("contoso/Payments/order-api");
         assertThat(repositories).not().containsText("order-api-read-only");
         screenshot(page, "catalogue-sources");

         Page french = screen(karim, "fr", "Sources");
         assertThat(french.locator("#repositories h3")).hasText("Dépôts");
         assertThat(french.locator("#repositories .access").first()).containsText("Lit les contrats, ouvre des PR");
         screenshot(french, "catalogue-sources-fr");
      }
   }

   // AC-03 — PR livrées: each pull request with its forge, link, kind and state
   @Test
   void AC03_theOverviewListsTheDeliveredPullRequestsWithTheirKindAndState() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = screen(karim, "en", "Overview");
         Locator delivered = page.locator("#delivered-pull-requests li");
         assertThat(delivered).hasCount(4);
         // most recent first, by the time each was opened
         assertThat(delivered.locator("a")).hasText(new String[]{"#43", "#42", "#44", "#45"});
         assertThat(page.locator("#decision-log")).not().containsText("contract");
         Locator merged = delivered.filter(new Locator.FilterOptions().setHasText("#42"));
         assertThat(merged.locator("a")).hasAttribute("href", "https://github.com/payments/order-api/pull/42");
         assertThat(merged).containsText("GitHub");
         assertThat(merged).containsText("examples");
         assertThat(merged).containsText("✓ Merged automatically");
         Locator correction = delivered.filter(new Locator.FilterOptions().setHasText("#43"));
         assertThat(correction).containsText("contract correction");
         assertThat(correction).containsText("openapi.yaml");
         assertThat(correction).containsText("Opened");
         assertThat(delivered.filter(new Locator.FilterOptions().setHasText("#44"))).containsText("contract update");
         assertThat(delivered.filter(new Locator.FilterOptions().setHasText("#45"))).containsText("Opened");
         screenshot(page, "catalogue-overview");

         Page french = screen(karim, "fr", "Vue d'ensemble");
         assertThat(french.locator("#delivered-pull-requests li").filter(new Locator.FilterOptions().setHasText("#42")))
               .containsText("✓ Fusionnée automatiquement");
         screenshot(french, "catalogue-overview-fr");
      }
   }

   private static Locator row(Locator algorithms, String algorithm) {
      return algorithms.locator("tbody tr", new Locator.LocatorOptions()
            .setHas(algorithms.page().locator("code", new Page.LocatorOptions().setHasText(algorithm))));
   }

   private Page screen(BrowserContext browser, String language, String tab) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName(tab).setExact(true)).click();
      return page;
   }
}
