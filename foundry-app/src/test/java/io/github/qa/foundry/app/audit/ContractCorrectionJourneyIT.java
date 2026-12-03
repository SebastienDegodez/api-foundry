package io.github.qa.foundry.app.audit;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Download;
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
import java.io.IOException;
import java.net.URL;
import java.nio.file.Files;
import org.junit.jupiter.api.Test;

/**
 * The correction of an audited contract in a browser (E1.9, E1.15, E2.4; PRD
 * §19, Audit des contrats, zone 4, and Prévisualisation avant PR, zones 1 to
 * 4): Inès asks for the fixed version of Order API 1.3, reads the diff of the
 * lines of its findings only and why each changed, downloads the contract read
 * in Microcks, and opens the pull request of the one read in her team's
 * repository, on GitHub simulated by Microcks ({@link GitHubSimulation}). The
 * screenshots land in {@code target/screenshots}. Needs Docker
 * (Testcontainers).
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

   // AC-01 — the misspelt reference changes on its one line, AC-02 — the error
   // response is added; a contract read in Microcks is downloaded, never written
   @Test
   void AC01_AC02_inesPreviewsTheFixOfTheMicrocksContractAndDownloadsIt() throws IOException {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "en");
         runAudit(page, "Run audit");

         Locator fix = page.locator("#fix");
         assertThat(fix.locator("h3")).hasText("Fix it");
         assertThat(fix.locator(".detail").first()).hasText("Keeps the structure, fixes 2 of 4 findings");
         assertThat(fix.getByRole(AriaRole.RADIO, new Locator.GetByRoleOptions().setName("Recreate the contract")))
               .isDisabled();
         screenshot(page, "audit-fix");

         preview(page, "Preview diff and open PR");
         assertThat(page.locator("#correction-heading")).hasText("Review the changes before the pull request");
         assertThat(page.locator("#correction-diff .removed"))
               .hasText(new String[]{"-                   $ref: '#/components/schemas/Adress'"});
         assertThat(page.locator("#correction-diff .added"))
               .hasText(new String[]{"+                   $ref: '#/components/schemas/Address'", "+         \"400\":",
                     "+           description: Bad request"});
         assertThat(page.locator("#correction-reasons .outcome"))
               .hasText(new String[]{"✓ now #/components/schemas/Address", "✓ response 400 added",
                     "! not fixed: Foundry never fixes this rule automatically",
                     "! not fixed: Foundry never fixes this rule automatically"});
         assertThat(page.locator("#correction-not-deliverable")).containsText("This contract was read in Microcks");
         assertThat(page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Open PR on GitHub")))
               .hasCount(0);
         // download only: no checks before opening a pull request that cannot open
         assertThat(page.locator("#correction-checks")).hasCount(0);
         // E1.14: the shipping address now resolves to a shape its consumers never
         // saw: a warning to check them, with the next minor version
         assertThat(page.locator("#compatibility-alert")).hasAttribute("role", "status");
         assertThat(page.locator("#compatibility-alert"))
               .containsText("! Risky for clients · version 1.3 → 1.4 suggested");
         assertThat(page.locator("#compatibility-changes li .message").first()).hasText(
               "shippingAddress now resolved (#/components/schemas/Adress named nothing): check its consumers");
         assertThat(page.locator("#correction-title"))
               .hasValue("foundry: fix the audit findings of Order API-1.3.yaml");
         screenshot(page, "audit-correction-preview");

         // PRD §19, Détail d'un écart, zones 1 and 2: the field-level differences,
         // one block per operation with the chip of its worst verdict
         page.locator("#differences-link").click();
         Locator differences = page.locator("#differences article");
         assertThat(differences.locator(".verdict-chip").first()).hasText("! Risky for clients");
         Locator row = differences.locator("tbody tr")
               .filter(new Locator.FilterOptions().setHasText("shippingAddress"));
         assertThat(row.locator(".contract")).hasText("points to #/components/schemas/Adress, which names nothing");
         assertThat(row.locator(".proposed")).hasText("resolved");
         assertThat(row.locator(".impact")).hasText("! Risky for clients");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Back to the changes")).click();

         Download download = page.waitForDownload(() -> page
               .getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Download fixed contract")).click());
         assertEquals("Order API-1.3.yaml", download.suggestedFilename());
         String fixed = Files.readString(download.path());
         assertTrue(fixed.contains("$ref: '#/components/schemas/Address'"), fixed);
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
         assertThat(page.locator("#correction-checks tbody td:first-child")).hasText(new String[]{"OpenAPI still valid",
               "APIExamples valid against the v1alpha1 schema", "Operation keys match the contract",
               "No secret in the pull request text", "AI-generated files flagged for review"});
         assertThat(page.locator("#correction-checks .outcome")).hasText(
               new String[]{"✓ Passed", "– Not applicable", "– Not applicable", "✓ Passed", "– Not applicable"});
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Open PR on GitHub")).click();

         // the pull request opened is linked right under the actions, not at the bottom
         assertThat(page.locator("#correction > .opened a")).hasText("https://github.com/payments/order-api/pull/44");
         screenshot(page, "audit-correction-pull-request");
      }
   }

   // E1.21: the preview in French
   @Test
   void theCorrectionPreviewSpeaksFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "fr");
         runAudit(page, "Lancer l'audit");
         assertThat(page.locator("#fix .detail").first()).hasText("Garde la structure, corrige 2 constats sur 4");

         preview(page, "Prévisualiser le diff et ouvrir la PR");
         assertThat(page.locator("#correction-heading")).hasText("Relire les changements avant la pull request");
         assertThat(page.locator("#correction-not-deliverable")).containsText("Ce contrat a été lu dans Microcks");
         screenshot(page, "audit-correction-preview-fr");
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
