package io.github.qa.foundry.app.audit;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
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
 * Story « Auditer son contrat » in a browser (E1.9, E1.19; PRD §19, Audit des
 * contrats, zones 1 to 3): Inès runs the audit of her team's contracts in
 * Microcks and in git on the Audit screen of the web component
 * {@code <microcks-foundry>}, reads the findings of Order API 1.3, each
 * explained with its rule and version, and downloads its SARIF report. The
 * screenshots land in {@code target/screenshots}. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AuditSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ContractAuditJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Constat expliqué, AC-02 — Les quatre familles de règles (FR-109)
   @Test
   void AC01_AC02_inesRunsTheAuditAndReadsOneExplainedFindingPerFamily() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "en");
         assertThat(page.getByRole(AriaRole.HEADING, new Page.GetByRoleOptions().setName("Audit contracts")))
               .isVisible();
         assertThat(page.locator("#ruleset")).hasText("Ruleset: foundry v1");
         runAudit(page, "Run audit");

         Locator order = contract(page, "Order API 1.3", "Microcks · secondary");
         assertThat(order.locator(".errors")).hasText("✕ 2");
         assertThat(order.locator(".warnings")).hasText("! 2");
         assertThat(order.locator(".action")).hasText("Selected");
         assertThat(contract(page, "Payment API 2.1", "Microcks · primary").locator(".errors")).hasText("✓ 0");
         Locator repository = contract(page, "Order API 1.3", "git · primary");
         assertThat(repository.locator(".errors")).hasText("✕ 6");
         assertThat(repository.locator(".source")).hasAttribute("title", "Read from openapi.yaml");
         assertThat(page.locator(".common-note")).hasText("common API Payment API 2.1 is a common API: no team owns"
               + " it, so every team may change it. Check with the teams that use it.");

         Locator findings = page.locator("#findings");
         assertThat(findings.locator("h3")).hasText("Order API 1.3 · findings");
         assertThat(findings.locator(".message"))
               .hasText(new String[]{"Unresolved reference #/components/schemas/Adress", "No 4xx response declared",
                     "Missing examples", "Inconsistent naming orderId / order_id"});
         assertThat(findings.locator(".where"))
               .hasText(new String[]{"POST /orders", "POST /orders", "GET /orders/{orderId}", "2 operations"});
         assertThat(findings.locator(".level")).hasText(new String[]{"✕ Error", "✕ Error", "! Warning", "! Warning"});
         assertThat(findings.locator(".why").first()).hasText("The schema this $ref points to does not exist in the"
               + " contract: consumers, code generators and Microcks cannot read the operation as written."
               + " Rule audit.references v1.");
         assertThat(page.locator(".tab[aria-current='page'] .count")).hasText("11");
         screenshot(page, "audit-contracts");
      }
   }

   // AC-03 — Export SARIF (FR-119): the report of 4 findings, and a contract
   // without defect gives none
   @Test
   void AC03_inesDownloadsTheSarifReportAndAContractWithoutDefectHasNoFinding() throws IOException {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "en");
         runAudit(page, "Run audit");
         assertThat(page.locator("#findings h3")).hasText("Order API 1.3 · findings");

         Download download = page.waitForDownload(
               () -> page.getByRole(AriaRole.LINK, new Page.GetByRoleOptions().setName("Download SARIF")).click());
         assertEquals("order-api-1.3.sarif", download.suggestedFilename());
         JsonNode run = new ObjectMapper().readTree(Files.readString(download.path())).path("runs").path(0);
         assertEquals(4, run.path("results").size());

         contract(page, "Payment API 2.1", "Microcks").getByRole(AriaRole.LINK).click();
         assertThat(page.locator("#findings h3")).hasText("Payment API 2.1 · findings");
         assertThat(page.locator("#findings tbody"))
               .hasText("No finding: this contract follows every rule of foundry v1.");
         assertThat(page.locator("#fix")).hasCount(0);
         screenshot(page, "audit-contract-without-defect");
      }
   }

   // E1.21: the screen in French
   @Test
   void theAuditScreenSpeaksFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "fr");
         runAudit(page, "Lancer l'audit");

         assertThat(page.locator("#findings h3")).hasText("Order API 1.3 · constats");
         assertThat(page.locator("#findings .message").first())
               .hasText("Référence introuvable #/components/schemas/Adress");
         assertThat(page.locator("#findings .level").first()).hasText("✕ Erreur");
         screenshot(page, "audit-contracts-fr");
      }
   }

   private Page auditScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Audit")).click();
      return page;
   }

   /**
    * Runs the audit and waits until it is over: the button reads its name again.
    */
   private static void runAudit(Page page, String run) {
      Locator button = page.locator(".audit .actions button");
      assertThat(button).hasText(run);
      button.click();
      assertThat(button).hasText(run, new LocatorAssertions.HasTextOptions().setTimeout(60_000));
   }

   private static Locator contract(Page page, String api, String source) {
      return page.locator("#audited-contracts tbody tr")
            .filter(new Locator.FilterOptions().setHas(page.locator(".api", new Page.LocatorOptions().setHasText(api))))
            .filter(new Locator.FilterOptions()
                  .setHas(page.locator("td.source", new Page.LocatorOptions().setHasText(source))));
   }
}
