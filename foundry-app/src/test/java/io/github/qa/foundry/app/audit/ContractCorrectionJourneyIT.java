package io.github.qa.foundry.app.audit;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.assertions.LocatorAssertions;
import com.microsoft.playwright.options.AriaRole;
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
 * The correction of an audited contract in a browser (E1.9, E1.15, E2.4; PRD
 * §19, Audit des contrats, zone 4, and Prévisualisation avant PR, zones 1 to
 * 4): Inès opens the pull request of Order API 1.3 read in her team's
 * repository, its primary source, on GitHub simulated by Microcks
 * ({@link GitHubSimulation}), and is offered no correction of its Microcks
 * copy, the secondary (the preview of a Microcks primary:
 * {@link MicrocksPrimaryCorrectionJourneyIT}). The screenshots land in
 * {@code target/screenshots}. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AuditSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ContractCorrectionJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // E2.4: audit-team designates no primary source, so its repository is the
   // primary of Order API and the Microcks copy its secondary: the fix card
   // offers no correction of it and says why
   @Test
   void theMicrocksCopyIsASecondarySourceAndOffersNoCorrection() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "en");
         runAudit(page, "Run audit");
         assertThat(contract(page, "Order API 1.3", "Microcks · secondary")).hasCount(1);

         Locator fix = page.locator("#fix");
         assertThat(fix.locator(".hint")).hasText("microcks:Order API-1.3.yaml is a secondary source: Foundry "
               + "compares it with its primary source git:openapi.yaml and never changes it");
         assertThat(fix.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Preview diff and open PR")))
               .isDisabled();
         screenshot(page, "audit-correction-secondary");
      }
   }

   // E2.4: the contract of the team's repository goes back there in a pull
   // request Inès opens herself
   @Test
   void inesOpensThePullRequestOfTheRepositoryContract() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "en");
         runAudit(page, "Run audit");
         contract(page, "Order API 1.3", "git · primary").getByRole(AriaRole.LINK).click();
         assertThat(page.locator("#fix .detail").first()).hasText("Keeps the structure, fixes 6 of 7 findings");

         preview(page, "Preview diff and open PR");
         assertThat(page.locator(".chip").filter(new Locator.FilterOptions().setHasText("Target")))
               .hasText("Target payments/order-api");
         assertThat(page.locator(".added-count")).hasText("+12");
         assertThat(page.locator(".removed-count")).hasText("−0");
         assertThat(page.locator("#correction-not-deliverable")).hasCount(0);
         // E1.14: six responses 400 the clients do not know yet: a warning, with
         // the next minor version
         assertThat(page.locator("#compatibility-alert")).hasAttribute("role", "status");
         assertThat(page.locator("#compatibility-alert"))
               .containsText("! Risky for clients · version 1.3 → 1.4 suggested");
         // PRD §19, Prévisualisation avant PR, zone 5: the checks of E1.10 on the
         // fixed contract and the pull request text
         assertThat(page.locator("#correction-checks tbody td:first-child"))
               .hasText(new String[]{"OpenAPI still valid", "APIExamples valid against the v1alpha1 schema",
                     "Operation keys match the contract", "Arazzo workflows are valid",
                     "No secret in the pull request text", "AI-generated files flagged for review"});
         assertThat(page.locator("#correction-checks .outcome")).hasText(new String[]{"✓ Passed", "– Not applicable",
               "– Not applicable", "– Not applicable", "✓ Passed", "– Not applicable"});
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Open PR on GitHub")).click();

         // the pull request opened is linked right under the actions, not at the bottom
         assertThat(page.locator("#correction > .opened a")).hasText("https://github.com/payments/order-api/pull/44");
         screenshot(page, "audit-correction-pull-request");

         // PRD §19, Vue d'ensemble, zone 8: the correction pull request is listed
         // with the forge and its kind
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Overview")).click();
         Locator delivered = page.locator("#delivered-pull-requests li")
               .filter(new Locator.FilterOptions().setHasText("#44"));
         assertThat(delivered.first().locator("a")).hasText("#44");
         assertThat(delivered.locator("a")).hasAttribute("href", "https://github.com/payments/order-api/pull/44");
         assertThat(delivered).containsText("GitHub");
         assertThat(delivered).containsText("contract correction");
         assertThat(delivered).containsText("openapi.yaml");
         assertThat(delivered).containsText("Opened");
      }
   }

   private Page auditScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Audit")).click();
      return page;
   }

   private static void runAudit(Page page, String run) {
      Locator button = page.locator(".audit .actions button");
      assertThat(button).hasText(run);
      button.click();
      assertThat(button).hasText(run, new LocatorAssertions.HasTextOptions().setTimeout(60_000));
   }

   private static void preview(Page page, String name) {
      Locator button = page.locator("#fix").getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName(name));
      assertThat(button).isEnabled();
      button.click();
   }

   private static Locator contract(Page page, String api, String source) {
      return page.locator("#audited-contracts tbody tr")
            .filter(new Locator.FilterOptions().setHas(page.locator(".api", new Page.LocatorOptions().setHasText(api))))
            .filter(new Locator.FilterOptions()
                  .setHas(page.locator("td.source", new Page.LocatorOptions().setHasText(source))));
   }
}
