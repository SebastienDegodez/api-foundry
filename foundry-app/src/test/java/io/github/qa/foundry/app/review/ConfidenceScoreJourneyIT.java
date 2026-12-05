package io.github.qa.foundry.app.review;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.row;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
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
import java.util.regex.Pattern;
import org.junit.jupiter.api.Test;

/**
 * Story « Voir le score de confiance de chaque artefact » in a browser (E4.3,
 * E4.6; PRD §19, Revue des exemples, zones 3 and 5): Claire, of
 * {@code confidence-team} whose threshold is 0.96, opens the review of API
 * Pastry 2.0; each example shows its score in the column Score, the one below
 * the threshold in amber with « below 0.96 », and « Why this example » shows
 * the contribution of each origin. One test per acceptance criterion.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "confidence-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ConfidenceScoreJourneyIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";
   private static final String MAXIMUM = "boundary.values price 999.99";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Score par artefact (FR-403): l'exemple ouvert affiche son score
   @Test
   void AC01_everyExampleShowsItsScoreInTheScoreColumn() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(claires.newPage(), "en");

         assertThat(row(page, OPERATION, MINIMUM).locator(".score .score-value")).hasText("0.96");
         assertThat(row(page, OPERATION, MAXIMUM).locator(".score .score-value")).hasText("0.94");
      }
   }

   // AC-02 — Score expliqué par l'origine (FR-406): le détail donne la
   // contribution de chaque origine
   @Test
   void AC02_whyThisExampleShowsTheContributionOfEachOrigin() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(claires.newPage(), "en");
         Locator minimum = row(page, OPERATION, MINIMUM);
         minimum.locator(".item-name").click();

         Locator why = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Why this example"));
         assertThat(why.locator(".confidence h4")).containsText("Confidence score 0.96");
         assertThat(why.locator(".shares tbody th")).hasText(new String[]{"technique", "contract", "dictionary"});
         assertThat(why.locator(".shares tbody td:not(.contribution)"))
               .hasText(new String[]{"2 × 1.00", "7 × 1.00", "2 × 0.80"});
         assertThat(why.locator(".shares .contribution")).hasText(new String[]{"0.18", "0.64", "0.14"});
         assertThat(why.locator(".confidence .weights"))
               .hasText("Fixed weights confidence.origins v1 by origin of the values; team threshold 0.96");
         screenshot(page, "review-confidence-score");

         page.evaluate("document.documentElement.dataset.theme = 'deep-ink'");
         screenshot(page, "review-confidence-score-deep-ink");
      }
   }

   // AC-03 — Comparaison au seuil (FR-403): seuil d'équipe, l'exemple en
   // dessous est marqué « sous le seuil » dans la revue
   @Test
   void AC03_anExampleBelowTheTeamThresholdIsMarkedInTheReview() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(claires.newPage(), "fr");

         assertThat(row(page, OPERATION, MAXIMUM).locator(".score.below .below-threshold")).hasText("sous 0.96");
         assertThat(row(page, OPERATION, MINIMUM).locator(".score")).not().hasClass(Pattern.compile("below"));
         screenshot(page, "review-confidence-below-fr");
      }
   }

   @Test
   @TestSecurity(user = "Claire", roles = "confidence-invalid-team")
   void aThresholdThatIsNotValidIsSaidAboveTheExamples() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(claires.newPage(), "en");

         assertThat(page.locator(".threshold-invalid")).containsText("is not valid");
         assertThat(page.locator(".threshold-invalid")).containsText("0.80");
      }
   }

   @Test
   void aValidThresholdSaysNothingAboveTheExamples() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = reviewed(claires.newPage(), "en");

         assertThat(page.locator(".threshold-invalid")).hasCount(0);
      }
   }

   /**
    * The Review screen of a fresh proposal of API Pastry 2.0 with the boundary
    * values only, as {@code ConfidenceScoreApiIT} generates it.
    */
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
