package io.github.qa.foundry.app.review;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.row;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.BoundingBox;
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
 * Story « Fusionner automatiquement au-dessus du seuil » in a browser (E4.3,
 * E1.13; PRD §19, Revue des exemples zone 1, Vue d'ensemble zone 9): Karim, of
 * {@code auto-accept-team} whose rule accepts from 0.90, generates the boundary
 * values of API Pastry 2.0; zone 1 says the rule is on, the examples at or
 * above 0.90 read « Accepted by team rule » with a Cancel button, and the
 * overview's decision log names the team rule; a cancellation sends the example
 * back to Karim. A team without the rule reads « auto-accept off ».
 */
@QuarkusTest
@TestSecurity(user = "Karim", roles = "auto-accept-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class AutomaticAcceptanceJourneyIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Fusion automatique autorisée : acceptée sans revue, au nom de la
   // règle
   @Test
   void AC01_anExampleAboveTheThresholdIsAcceptedByTheTeamRuleAndTheHeaderSaysTheRuleIsOn() {
      try (BrowserContext karims = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(karims.newPage(), "en");

         assertThat(page.locator("#auto-accept")).hasText("auto-accept on · from 0.90");
         Locator minimum = row(page, OPERATION, MINIMUM);
         assertThat(minimum.locator(".verdict.automatically_accepted")).containsText("Accepted by team rule");
         assertThat(minimum.locator(".cancel-acceptance")).hasText("Cancel");
         screenshot(page, "s07-review-auto-accepted");

         page.locator("#theme").selectOption("deep-ink");
         assertThat(page.locator("html")).hasAttribute("data-theme", "deep-ink");
         assertThat(page.locator("microcks-foundry")).hasAttribute("theme", "deep-ink");
         assertThat(page.locator("#theme")).hasValue("deep-ink");
         screenshot(page, "s07-review-auto-accepted-deep-ink");
      }
   }

   // AC-01, NFR-006 — le journal des décisions nomme la règle d'équipe
   @Test
   void AC01_theDecisionLogNamesTheTeamRule() {
      try (BrowserContext karims = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(karims.newPage(), "en");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Overview").setExact(true)).click();

         Locator log = page.locator("#decision-log");
         assertThat(log.locator(".log li", new Locator.LocatorOptions().setHasText("Team rule auto-accepted")).first())
               .isVisible();
         assertThat(log.locator("#team-rule")).containsText("on for this space");
         screenshot(page, "s07-overview-decision-log");
         // The whole overview down to zone 9, under the shell bar and its pickers.
         page.setViewportSize(1280, 3000);
         page.evaluate("window.scrollTo(0, 0)");
         BoundingBox zone9 = log.boundingBox();
         page.setViewportSize(1280, (int) Math.ceil(zone9.y + zone9.height) + 32);
         assertThat(page.locator("#preferences")).isInViewport();
         page.screenshot(new Page.ScreenshotOptions()
               .setPath(ReviewScreen.SCREENSHOTS.resolve("s07-overview-decision-log-zone9.png")));
      }
   }

   // AC-02 — Sans autorisation, rien n'est fusionné automatiquement
   @Test
   @TestSecurity(user = "Claire", roles = "payments-team")
   void AC02_aTeamWithoutTheRuleReadsAutoAcceptOff() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(claires.newPage(), "fr");

         assertThat(page.locator("#auto-accept")).hasText("acceptation automatique désactivée");
         assertThat(page.locator(".verdict.automatically_accepted")).hasCount(0);
         screenshot(page, "s07-review-auto-accept-off-fr");
      }
   }

   // AC-03 — Annulation : l'exemple revient à Karim, le journal la garde
   @Test
   void AC03_cancellingAnAutomaticAcceptanceSendsTheExampleBackForReview() {
      try (BrowserContext karims = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(karims.newPage(), "en");
         Locator minimum = row(page, OPERATION, MINIMUM);

         minimum.locator(".cancel-acceptance").click();

         assertThat(minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accept"))).isVisible();
         screenshot(page, "s07-review-acceptance-cancelled");
      }
   }

   // AC-03 — Après l'approbation, l'exemple est retiré une fois : plus
   // d'« Annuler », une PR de retrait est proposée
   @Test
   void AC03_cancellingAfterApprovalWithdrawsTheExampleOnce() {
      try (BrowserContext karims = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(karims.newPage(), "en");
         Locator accept = page.locator("#items > li .actions button.primary");
         for (int left = accept.count(); left > 0; left--) {
            accept.first().click();
            assertThat(accept).hasCount(left - 1);
         }
         page.locator("#approve").click();
         assertThat(page.locator("#download")).isVisible();
         Locator minimum = row(page, OPERATION, MINIMUM);

         minimum.locator(".cancel-acceptance").click();

         assertThat(page.locator("#withdrawal")).isVisible();
         assertThat(minimum.locator(".verdict.withdrawn")).containsText("Withdrawn by Karim");
         assertThat(minimum.locator(".cancel-acceptance")).hasCount(0);
         screenshot(page, "s07-review-acceptance-withdrawn");
      }
   }

   private Page reviewed(Page page, String language) {
      page.navigate(index + "#generate");
      page.locator("#language").selectOption(language);
      page.locator("#contract").setInputFiles(ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT));
      page.locator("input[name=technique][value=nominal]").uncheck();
      page.locator("input[name=technique][value=declared-error]").uncheck();
      page.locator("input[name=technique][value=boundary-values]").check();
      page.locator("#generate").click();
      assertThat(row(page, OPERATION, MINIMUM)).isVisible();
      return page;
   }
}
