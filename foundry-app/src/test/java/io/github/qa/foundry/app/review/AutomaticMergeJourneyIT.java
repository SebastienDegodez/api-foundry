package io.github.qa.foundry.app.review;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.restassured.RestAssured.given;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import jakarta.inject.Inject;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URL;
import java.nio.file.Files;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.UUID;
import org.junit.jupiter.api.Test;

/**
 * The automatic merge in a browser (E4.3; PRD §19, Revue des exemples zone 1,
 * Vue d'ensemble zone 9), in the standalone page: Karim, of
 * {@code auto-merge-team} whose rules accept from 0.90 and merge, opens the
 * review of a proposal whose pull request Foundry merged; zone 1 says
 * auto-merge is on and the pull request is merged by the team rule, with its
 * merge commit; the overview's decision log counts it. Language and colours are
 * chosen through the shell bar's pickers.
 */
@QuarkusTest
@QuarkusTestResource(value = AutomaticMergeSimulation.Journey.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "Karim", roles = "auto-merge-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class AutomaticMergeJourneyIT {
   private static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   /**
    * The proposal both screens show: merged once, so the journal holds its
    * decisions once.
    */
   private static String merged;

   @Inject
   SubmitProposalHandler submitProposal;

   // AC — the review says the team rule merged the pull request
   @Test
   void theReviewSaysTheTeamRuleMergedThePullRequest() {
      String proposal = mergedOnce();
      try (BrowserContext karims = ReviewScreen.browser(context.browser())) {
         Page page = opened(karims.newPage(), proposal, "en");

         assertThat(page.locator("#auto-merge")).hasText("auto-merge on");
         assertThat(page.locator("#automatic-merge")).containsText("Merged by team rule · 9f8e7d6");
         assertThat(page.locator("#automatic-merge a")).hasAttribute("href",
               "https://github.com/payments/order-api/pull/42");
         screenshot(page, "s07b-review-auto-merged");

         page.locator("#theme").selectOption("deep-ink");
         assertThat(page.locator("html")).hasAttribute("data-theme", "deep-ink");
         screenshot(page, "s07b-review-auto-merged-deep-ink");
      }
   }

   // AC — en français, et le journal de la vue d'ensemble compte la fusion
   @Test
   void theOverviewCountsTheMergeInFrench() {
      String proposal = mergedOnce();
      try (BrowserContext karims = ReviewScreen.browser(context.browser())) {
         Page page = opened(karims.newPage(), proposal, "fr");
         assertThat(page.locator("#automatic-merge")).containsText("Fusionnée par la règle d'équipe · 9f8e7d6");
         screenshot(page, "s07b-review-auto-merged-fr");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Vue d'ensemble").setExact(true)).click();

         assertThat(page.locator("#merge-rule")).containsText("fusion automatique activée pour cet espace");
         screenshot(page, "s07b-overview-merge-rule-fr");
      }
   }

   private Page opened(Page page, String proposal, String language) {
      page.navigate(index.toString() + "?proposal=" + proposal);
      page.locator("#language").selectOption(language);
      assertThat(page.locator("#automatic-merge")).isVisible();
      return page;
   }

   private String mergedOnce() {
      if (merged == null) {
         merged = merged();
      }
      return merged;
   }

   /**
    * A proposal the team rule accepted, whose pull request Foundry opened, then
    * merged.
    */
   private String merged() {
      String proposal = UUID.randomUUID().toString();
      submitProposal.handle(new SubmitProposal(proposal, new TeamSpaceId("auto-merge-team"), "Order API", "1.3",
            "order-api-1.3", List.of(new SubmittedFile("examples/order-api-1.3.examples.yaml", EXAMPLES)),
            List.of(new ReviewItemDraft(new OperationKey("POST /orders"), "nominal", "nominal", Optional.empty(),
                  List.of(new ValueDraft("request.body.reference", "\"ORD-104233\"", "contract")), List.of())),
            List.of(), List.of(), List.of(), Optional.of(new SubmittedFile("openapi.yaml", contract()))));
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("title", "foundry: examples for Order API 1.3", "body", "Exemples relus par Karim.")).when()
            .put("/api/proposals/{id}/pull-request-description", proposal).then().statusCode(200);
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("repository", "payments/order-api", "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposal).then().statusCode(201);
      return proposal;
   }

   private static String contract() {
      try {
         return Files.readString(ReferenceDatasets.path("reference/order-api-1.3/order-api-1.3.yaml"));
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
