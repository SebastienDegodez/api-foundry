package io.github.qa.foundry.app.delivery;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import jakarta.inject.Inject;
import java.net.URL;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Lina, QA of delivery-team, opens the pull request of the examples she
 * accepted from the Review screen, in the standalone page (E1.5, E1.13; PRD
 * §19, Revue des exemples zone 6, Prévisualisation avant PR zones 1, 4 and 5):
 * « Open PR on GitHub » in the delivery bar opens the preview with the files
 * touched; she reviews the title and description, opens the pull request onto
 * GitHub simulated by Microcks ({@link PullRequestSimulation}) and reads its
 * link, which the overview's deliveries and decision log then show. A
 * repository another team owns, or a failed check, opens nothing and says why,
 * in English and in French; without an accepted example only the ZIP is
 * offered. Language and colours are chosen through the shell bar's pickers; the
 * screenshots land in {@code target/screenshots}. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = PullRequestSimulation.Journey.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "lina", roles = "delivery-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class PullRequestFromReviewJourneyIT {
   private static final String INVALID_EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n"
         + "metadata:\n  name: Order API\n  version: '1.3'\noperations:\n  GET /unknown: {}\n";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   SubmitProposalHandler submitProposal;

   // AC-01 and AC-02: from the delivery bar to the pull request opened, its
   // link shown and traced in the journal
   @Test
   void linaOpensThePullRequestFromTheReview() {
      String proposal = accepted(PullRequestFromReviewApiIT.submitted(submitProposal));
      try (BrowserContext linas = ReviewScreen.browser(context.browser())) {
         Page page = opened(linas.newPage(), proposal, "en", "paper");
         Locator open = page.locator("#pull-request-open");
         assertThat(open).hasText("Open PR on GitHub");
         assertThat(page.locator(".delivery")).not().containsText("coming next");
         screenshot(page, "pr-from-ui-review-en-paper");
         themed(page, "deep-ink");
         screenshot(page, "pr-from-ui-review-en-deep-ink");
         themed(page, "paper");

         open.click();
         Locator preview = page.locator("#preview");
         assertThat(preview.locator("#preview-files li")).hasCount(1);
         assertThat(preview.locator("#preview-files")).containsText("examples/order-api-1.3.examples.yaml");
         assertThat(page.locator("#pull-request-target")).hasValue("github:payments/order-api");
         assertThat(page.locator("#pull-request-base")).hasValue("main");
         page.locator("#preview-title").fill("foundry: examples for Order API 1.3");
         // edited, not saved: opening sends the text the screen shows (AC-02)
         page.locator("#preview-body").fill("Exemples relus par Lina.");
         screenshot(page, "pr-from-ui-preview-en-paper");
         themed(page, "deep-ink");
         screenshot(page, "pr-from-ui-preview-en-deep-ink");
         themed(page, "paper");

         page.locator("#preview-pull-request").click();
         assertThat(page.locator("#pull-request-opened a")).hasText(PullRequestFromReviewApiIT.ADDRESS);
         assertThat(page.locator("#pull-request-opened a")).hasAttribute("href", PullRequestFromReviewApiIT.ADDRESS);
         assertThat(page.locator(".chip.branch")).containsText("foundry/order-api-1.3-");
         assertThat(page.locator("#preview-pull-request")).isDisabled();
         assertThat(page.locator("#preview .chips").first()).containsText("Proposed by Nominal");
         screenshot(page, "pr-from-ui-preview-opened-en-paper");
         // the proposer is filled in French too, the language picked once opened
         page.locator("#language").selectOption("fr");
         assertThat(page.locator("#preview .chips").first()).containsText("Proposé par Nominal");
         screenshot(page, "pr-from-ui-preview-opened-fr-follow-picker");
         page.locator("#language").selectOption("en");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Overview").setExact(true)).click();
         assertThat(page.locator("#delivered-pull-requests a")).hasText("#42");
         assertThat(page.locator("#delivered-pull-requests a")).hasAttribute("href",
               PullRequestFromReviewApiIT.ADDRESS);
         assertThat(page.locator("#decision-log")).containsText("lina opened the pull request of nominal");
         screenshot(page, "pr-from-ui-overview-en-paper");
      }
   }

   // AC-03: a repository another team owns opens nothing, the cause shown in
   // French, then in English
   @Test
   void aRepositoryAnotherTeamOwnsIsRefusedInFrenchAndEnglish() {
      String proposal = accepted(PullRequestFromReviewApiIT.submitted(submitProposal));
      try (BrowserContext linas = ReviewScreen.browser(context.browser())) {
         Page page = opened(linas.newPage(), proposal, "fr", "paper");
         assertThat(page.locator("#pull-request-open")).hasText("Ouvrir la PR sur GitHub");
         screenshot(page, "pr-from-ui-review-fr-paper");
         themed(page, "deep-ink");
         screenshot(page, "pr-from-ui-review-fr-deep-ink");
         themed(page, "paper");

         page.locator("#pull-request-open").click();
         assertThat(page.locator("#preview-checks tbody tr")).hasCount(6);
         page.locator("#pull-request-target").selectOption("github:payments/claims-api");
         page.locator("#preview-pull-request").click();
         assertThat(page.locator("#pull-request-refused"))
               .hasText("Le dépôt payments/claims-api appartient à l'équipe payments-team : seule son équipe propose "
                     + "les exemples de ses contrats et y ouvre des pull requests");
         assertThat(page.locator("#pull-request-opened")).hasCount(0);
         screenshot(page, "pr-from-ui-preview-refused-fr-paper");
         themed(page, "deep-ink");
         screenshot(page, "pr-from-ui-preview-refused-fr-deep-ink");

         page.locator("#language").selectOption("en");
         page.locator("#preview-pull-request").click();
         assertThat(page.locator("#pull-request-refused"))
               .hasText("The repository payments/claims-api belongs to the team payments-team: only its team proposes "
                     + "examples of its contracts and opens pull requests onto it");
         screenshot(page, "pr-from-ui-preview-refused-en-deep-ink");
         given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions").then()
               .statusCode(200).body("entries.findAll { it.decision == 'pull_request_opened' }.size()", equalTo(0));
      }
   }

   // The texts Foundry computes follow the language picker, not the language
   // the screen was loaded in: opened in English, then Français picked, the
   // refusal, the checks and the proposers are written again in French
   @Test
   void theTextsFoundryComputesFollowThePickerOfTheShell() {
      String proposal = accepted(PullRequestFromReviewApiIT.submitted(submitProposal));
      try (BrowserContext linas = ReviewScreen.browser(context.browser())) {
         Page page = opened(linas.newPage(), proposal, "en", "paper");
         page.locator("#pull-request-open").click();
         page.locator("#pull-request-target").selectOption("github:payments/claims-api");
         page.locator("#preview-pull-request").click();
         assertThat(page.locator("#pull-request-refused")).hasText("The repository payments/claims-api belongs to the "
               + "team payments-team: only its team proposes examples of its contracts and opens pull requests onto it");
         assertThat(page.locator("#preview-checks tbody tr").first()).containsText("OpenAPI valid");
         assertThat(page.locator("#preview-checks tbody tr").last()).containsText("AI file flagged");
         assertThat(page.locator("#preview .chips").first()).containsText("Proposed by Nominal");

         page.locator("#language").selectOption("fr");
         assertThat(page.locator("#pull-request-refused"))
               .hasText("Le dépôt payments/claims-api appartient à l'équipe payments-team : seule son équipe propose "
                     + "les exemples de ses contrats et y ouvre des pull requests");
         assertThat(page.locator("#preview-checks tbody tr td:first-child")).hasText(new String[]{"OpenAPI valide",
               "APIExamples valides contre v1alpha1", "Clés d'opération conformes au contrat",
               "Workflows Arazzo valides", "Absence de secret", "Fichier IA signalé"});
         assertThat(page.locator("#preview .chips").first()).containsText("Proposé par Nominal");
         screenshot(page, "pr-from-ui-preview-refused-fr-follow-picker");

         page.locator("#language").selectOption("en");
         assertThat(page.locator("#pull-request-refused")).containsText("The repository payments/claims-api belongs");
         assertThat(page.locator("#preview-checks tbody tr").first()).containsText("OpenAPI valid");
      }
   }

   // AC-03, domain example 2: a failed check keeps the button disabled and is
   // named
   @Test
   void aFailedCheckKeepsTheButtonDisabledAndIsNamed() {
      String proposal = accepted(PullRequestFromReviewApiIT.submitted(submitProposal, INVALID_EXAMPLES));
      try (BrowserContext linas = ReviewScreen.browser(context.browser())) {
         Page page = opened(linas.newPage(), proposal, "en", "paper");
         page.locator("#pull-request-open").click();
         assertThat(page.locator("#preview-checks tbody tr.failed")).not().hasCount(0);
         assertThat(page.locator("#preview-pull-request")).isDisabled();
         assertThat(page.locator("#pull-request-blocked")).containsText("Operation keys match the contract");
         screenshot(page, "pr-from-ui-preview-blocked-en-paper");
      }
   }

   // Domain example 3: without an accepted example, only the ZIP is offered
   // and the pull request is said unavailable
   @Test
   void withoutAnAcceptedExampleOnlyTheZipIsOffered() {
      String proposal = PullRequestFromReviewApiIT.submitted(submitProposal);
      try (BrowserContext linas = ReviewScreen.browser(context.browser())) {
         Page page = opened(linas.newPage(), proposal, "en", "paper");
         assertThat(page.locator("#pull-request-open")).isDisabled();
         assertThat(page.locator("#pull-request-unavailable"))
               .hasText("No example accepted: no pull request to open, the ZIP stays available");
         assertThat(page.locator("#approve")).isEnabled();
         screenshot(page, "pr-from-ui-review-unavailable-en-paper");
      }
   }

   private Page opened(Page page, String proposal, String language, String theme) {
      page.navigate(index.toString() + "?proposal=" + proposal);
      page.locator("#language").selectOption(language);
      themed(page, theme);
      assertThat(page.locator("#pull-request-open")).isVisible();
      return page;
   }

   private static void themed(Page page, String theme) {
      page.locator("#theme").selectOption(theme);
      assertThat(page.locator("html")).hasAttribute("data-theme", theme);
   }

   private static String accepted(String proposal) {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "POST /orders", "itemName", "nominal")).when()
            .post("/api/proposals/{id}/items/accept", proposal).then().statusCode(200);
      return proposal;
   }
}
