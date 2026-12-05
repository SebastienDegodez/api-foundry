package io.github.qa.foundry.app.ownership;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.assertions.LocatorAssertions;
import com.microsoft.playwright.options.AriaRole;
import com.microsoft.playwright.options.SelectOption;
import io.github.qa.foundry.app.audit.AuditSources;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.github.GitHubSimulation;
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
 * The API ownership rule on the web page (§11 Isolation, PRD §19 Générer and
 * Audit des contrats): the Generate screen lists every API of Microcks, the
 * team's own first, filters by owner or Microcks label, keeps another team's
 * API read only (« belongs to shop-team ») and warns that a common API is
 * common; the Audit screen marks the common API. Microcks is a real one in a
 * container ({@link AuditSources}). Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AuditSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ApiOwnershipJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01, AC-02, AC-03: the APIs the team may change first (its own and the
   // common ones); another team's API read
   // only; a common API with its warning; a Microcks label filters
   @Test
   void AC01_AC03_inesSeesHerTeamsApisFirstAnotherTeamsReadOnlyAndTheCommonOneWarned() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = generateScreen(ines, "en");
         Locator apis = page.locator("#microcks-api option");
         assertThat(apis).hasText(new String[]{"Choose an API", "Order API 1.3", "Payment API 2.1 · common API"},
               new LocatorAssertions.HasTextOptions().setTimeout(30_000));
         screenshot(page, "api-ownership-my-apis");

         page.locator("#microcks-filter").selectOption("all");
         assertThat(apis).containsText(new String[]{"Choose an API", "Order API 1.3", "Payment API 2.1 · common API",
               "Shop API 1.0 · belongs to shop-team"});
         page.locator("#microcks-api").selectOption(new SelectOption().setLabel("Shop API 1.0 · belongs to shop-team"));
         assertThat(page.locator("#api-ownership"))
               .hasText("Shop API 1.0 belongs to the team shop-team: only its team changes it");
         assertThat(page.locator("#generate")).isDisabled();
         screenshot(page, "api-ownership-another-team");

         page.locator("#microcks-api").selectOption(new SelectOption().setLabel("Payment API 2.1 · common API"));
         assertThat(page.locator("#api-ownership")).containsText("Payment API 2.1 is a common API");
         assertThat(page.locator("#generate")).isEnabled();
         screenshot(page, "api-ownership-common");

         page.locator("#microcks-filter").selectOption("label:domain=orders");
         assertThat(apis).hasText(new String[]{"Choose an API", "Order API 1.3"});
      }
   }

   // AC-04: the audit lists the team's contracts and the common one, marked
   @Test
   void AC04_theAuditMarksTheCommonApi() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = ines.newPage();
         page.addInitScript("localStorage.setItem('foundry.language', 'en')");
         page.navigate(index.toString());
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Audit")).click();
         Locator run = page.locator(".audit .actions button");
         assertThat(run).hasText("Run audit");
         run.click();
         Locator rows = page.locator("#audited-contracts tbody tr");
         assertThat(rows).hasCount(3, new LocatorAssertions.HasCountOptions().setTimeout(60_000));
         assertThat(rows.filter(new Locator.FilterOptions().setHasText("Payment API 2.1")).locator(".common"))
               .hasText("common API");
         assertThat(rows.filter(new Locator.FilterOptions().setHasText("Shop API"))).hasCount(0);
         screenshot(page, "api-ownership-audit");
      }
   }

   // E1.21: the ownership in French
   @Test
   void theOwnershipSpeaksFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = generateScreen(ines, "fr");
         assertThat(page.locator("#microcks-filter option").first())
               .hasText("Mes API : celles de mon équipe et les communes");
         page.locator("#microcks-filter").selectOption("all");
         page.locator("#microcks-api")
               .selectOption(new SelectOption().setLabel("Shop API 1.0 · appartient à shop-team"));
         assertThat(page.locator("#api-ownership"))
               .hasText("Shop API 1.0 appartient à l'équipe shop-team : seule son équipe la modifie");
         screenshot(page, "api-ownership-another-team-fr");
         page.locator("#microcks-api").selectOption(new SelectOption().setLabel("Payment API 2.1 · API commune"));
         assertThat(page.locator("#api-ownership")).containsText("Payment API 2.1 est une API commune");
         screenshot(page, "api-ownership-common-fr");
      }
   }

   private Page generateScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index + "#generate");
      assertThat(page.locator("#microcks-filter")).isVisible();
      return page;
   }
}
