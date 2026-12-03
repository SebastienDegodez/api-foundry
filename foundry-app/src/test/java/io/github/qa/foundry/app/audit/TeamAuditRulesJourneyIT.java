package io.github.qa.foundry.app.audit;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.assertions.LocatorAssertions;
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
 * Feature « Régler les règles d'audit de l'équipe » in a browser (E1.18,
 * FR-118; PRD §19, Audit des contrats zones 1 and 3, Contexte zone 2): the
 * Audit screen of {@code <microcks-foundry>} names the team ruleset and counts
 * the rules turned off; the findings carry the level the team chose and, for
 * the rules inspired by the OWASP API Top 10, their category; the Context
 * screen lists the rules with their version and level. Order API 1.3 sits in a
 * real Microcks ({@link TeamAuditRulesSources}), common to these team spaces.
 * The screenshots land in {@code target/screenshots}. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = TeamAuditRulesSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class TeamAuditRulesJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-02 — Jeu sécurité OWASP, AC-03 — Règle désactivée (zones 1 and 3)
   @Test
   void AC02_AC03_paymentsTeamReadsItsRulesetTheDisabledRuleAndASecurityFinding() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "en");
         runAudit(page, "Run audit");
         assertThat(page.locator("#ruleset")).hasText("Ruleset: payments-team v3");
         assertThat(page.locator("#disabled-rules")).hasText("1 rule disabled");
         assertThat(page.locator("#disabled-rules")).hasAttribute("title",
               "Disabled in .foundry/rules/audit.yaml: audit.naming v1");

         Locator findings = page.locator("#findings");
         assertThat(findings.locator("h3")).hasText("Order API 1.3 · findings");
         assertThat(findings.locator(".message", new Locator.LocatorOptions().setHasText("Inconsistent naming")))
               .hasCount(0);
         Locator authentication = findings.locator("tbody tr",
               new Locator.LocatorOptions().setHasText("Authentication missing"));
         assertThat(authentication.first().locator(".level")).hasText("✕ Error");
         assertThat(authentication.first()).containsText("API2:2023");
         assertThat(findings.locator("tbody tr", new Locator.LocatorOptions().setHasText("No 4xx response declared"))
               .locator(".level")).hasText("✕ Error");
         screenshot(page, "team-audit-rules-audit");
      }
   }

   // AC-01 — Niveau par équipe (FR-118): claims-team reads the same rule as a
   // warning
   @Test
   @TestSecurity(user = "ines", roles = "claims-team")
   void AC01_claimsTeamReadsTheMissing4xxResponseAsAWarning() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = auditScreen(ines, "en");
         runAudit(page, "Run audit");
         assertThat(page.locator("#ruleset")).hasText("Ruleset: claims-team v1");
         assertThat(page.locator("#disabled-rules")).hasCount(0);
         assertThat(page.locator("#findings tbody tr", new Page.LocatorOptions().setHasText("No 4xx response declared"))
               .locator(".level")).hasText("! Warning");
         screenshot(page, "team-audit-rules-claims");
      }
   }

   // Contexte zone 2 (Algorithmes): the rules of the team ruleset, in English and
   // in French (E1.21)
   @Test
   void theContextScreenListsTheTeamRulesWithTheirLevel() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(ines, "en");
         Locator rules = page.locator("#audit-rules");
         assertThat(rules.locator("h3")).hasText("Audit rules");
         assertThat(rules.locator(".ruleset")).hasText("Ruleset payments-team v3");
         assertThat(rules.locator("tbody tr")).hasCount(14);
         assertThat(rule(rules, "audit.naming").locator(".level")).containsText("Disabled");
         assertThat(rule(rules, "security.authentication").locator(".level")).containsText("Error");
         assertThat(rule(rules, "security.authentication")).containsText("API2:2023");
         screenshot(page, "team-audit-rules-context");

         Page french = contextScreen(ines, "fr");
         assertThat(rule(french.locator("#audit-rules"), "audit.naming").locator(".level")).containsText("Désactivée");
         screenshot(french, "team-audit-rules-context-fr");
      }
   }

   private Page auditScreen(BrowserContext browser, String language) {
      Page page = open(browser, language);
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Audit")).click();
      return page;
   }

   private Page contextScreen(BrowserContext browser, String language) {
      Page page = open(browser, language);
      page.getByRole(AriaRole.BUTTON,
            new Page.GetByRoleOptions().setName("en".equals(language) ? "Context" : "Contexte").setExact(true)).click();
      return page;
   }

   private Page open(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      return page;
   }

   private static void runAudit(Page page, String run) {
      Locator button = page.locator(".audit .actions button");
      assertThat(button).hasText(run);
      button.click();
      assertThat(button).hasText(run, new LocatorAssertions.HasTextOptions().setTimeout(60_000));
   }

   private static Locator rule(Locator rules, String rule) {
      return rules.locator("tbody tr", new Locator.LocatorOptions()
            .setHas(rules.page().locator("code", new Page.LocatorOptions().setHasText(rule))));
   }
}
