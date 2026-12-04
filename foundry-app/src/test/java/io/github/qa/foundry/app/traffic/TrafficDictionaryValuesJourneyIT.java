package io.github.qa.foundry.app.traffic;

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
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.io.IOException;
import java.net.URL;
import java.nio.file.Files;
import java.nio.file.Path;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * The values of a team's traffic proposed to its dictionaries in a browser
 * (E4.7; PRD §19, Contexte, zone 4 « Mémoire »: « Values learned from traffic
 * wait here »): Claire sees {@code SHIPPED}, seen in 12 calls, proposed to
 * {@code order-status.csv} on the Context screen of the web component
 * {@code <microcks-foundry>}, accepts it and sees the pull request preview
 * adding the one line, or discards {@code DELAYED} for good. The traffic is a
 * real protobuf export to the OTLP receiver ({@link TrafficValuesSources}). The
 * screenshots land in {@code target/screenshots}.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "values-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class TrafficDictionaryValuesJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   @ConfigProperty(name = "foundry.decisions.directory")
   String decisions;

   @BeforeEach
   void theCollectorExportedTheTrafficAndNothingWasDiscarded() throws IOException {
      TrafficValuesSources.exported(receiver.port());
      Files.deleteIfExists(Path.of(decisions, TrafficValuesSources.TEAM, "memory-discards.jsonl"));
   }

   // AC-01, AC-02 — SHIPPED is proposed to order-status.csv, seen 12×, and
   // accepting it previews the pull request adding the one line SHIPPED
   @Test
   void claireSeesAValueOfTheTrafficProposedAndPreviewsItsPullRequest() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         Locator memory = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Memory"));
         Locator values = memory.locator("#traffic-values");
         assertThat(values.locator(".field")).hasText(new String[]{"order.status", "order.status"});
         assertThat(values.locator(".learned")).hasText(new String[]{"SHIPPED", "DELAYED"});
         assertThat(values.locator(".seen")).hasText(new String[]{"12×", "2×"});
         assertThat(values.locator(".dictionary")).hasText(new String[]{"order-status.csv", "order-status.csv"});
         screenshot(page, "context-traffic-values");

         memory.getByRole(AriaRole.BUTTON,
               new Locator.GetByRoleOptions().setName("Promote SHIPPED of order.status to order-status.csv")).click();
         Locator preview = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview"));
         assertThat(preview.locator(".file code")).hasText(".foundry/dictionaries/order-status.csv");
         assertThat(preview.locator("#change-diff .added")).hasText(new String[]{"+ SHIPPED"});
         assertThat(preview.locator("#change-diff .removed")).hasCount(0);
         screenshot(page, "context-traffic-values-preview");
      }
   }

   // AC-03 — a discarded value leaves the proposals and is not proposed again
   @Test
   void claireDiscardsAValueOfTheTrafficForGood() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         Locator memory = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Memory"));
         memory.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Discard DELAYED of order.status"))
               .click();

         assertThat(memory.getByRole(AriaRole.STATUS))
               .hasText("Discarded: DELAYED of order.status will not be proposed again.");
         assertThat(memory.locator("#traffic-values .learned")).hasText(new String[]{"SHIPPED"});
         screenshot(page, "context-traffic-values-discarded");
      }
   }

   private Page contextScreen(BrowserContext browser) {
      Page page = browser.newPage();
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Context").setExact(true)).click();
      return page;
   }
}
