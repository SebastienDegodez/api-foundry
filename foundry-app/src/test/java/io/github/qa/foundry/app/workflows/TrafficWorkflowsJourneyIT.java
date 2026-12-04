package io.github.qa.foundry.app.workflows;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.github.qa.foundry.app.workflows.CorrelatedExports.CONTRACT;
import static io.github.qa.foundry.app.workflows.CorrelatedExports.JOURNEY;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Download;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.github.qa.foundry.app.traffic.OtlpReceiver;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.io.IOException;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;

/**
 * Story « Construire un workflow depuis des appels corrélés » in a browser
 * (E3.1, §14 H9; PRD §19, Workflows, zones 1 to 4): the traffic journeys team's
 * Collector exports 18 sessions of « Place and pay an order » and 4 without
 * payment, each correlated by its {@code x-correlation-id}, and 2 sessions of 3
 * calls correlated by their trace only. Claire builds from traffic with the
 * correlation of zone 4: one workflow of 4 steps on 18 sessions, its variants
 * listed; then with a header no call carries, trace_id standing in: the 3 steps
 * of the trace sessions, « Needs review ». The screenshots land in
 * {@code target/screenshots}.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "traffic-journeys-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class TrafficWorkflowsJourneyIT {
   private static final String TOKEN = "fdy_tr4ff1cj0urn3y5tr4ff1c";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   private boolean exported;

   @BeforeEach
   void theTeamObservedItsJourneys() throws InterruptedException {
      if (!exported) {
         CorrelatedExports exports = new CorrelatedExports(receiver.port(), TOKEN);
         exports.sessions(1, 18, true, JOURNEY);
         exports.sessions(101, 4, true, List.of("POST /orders", "GET /orders/{orderId}"));
         exports.sessions(201, 2, false, JOURNEY.subList(0, 3));
         exported = true;
      }
   }

   // AC-01 and AC-03 on the Workflows screen: build from traffic, read, preview,
   // download
   @Test
   void claireBuildsTheWorkflowOfTheJourneyMostSessionsFollowThenDownloadsIt() throws IOException {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = workflowsScreen(claire, "en");
         assertThat(page.locator("#correlation-header")).hasValue("x-correlation-id");
         assertThat(page.locator("#trace-fallback")).isChecked();
         build(page);

         Locator documents = page.locator("#workflow-documents tbody tr");
         assertThat(documents.locator(".built-from")).hasText("Traffic · x-correlation-id · 18 sessions");
         assertThat(documents.locator(".status")).hasText("✓ Valid");
         assertThat(page.locator("#structure-validated")).hasText("Structure validated by Foundry");
         Locator steps = page.locator("#workflow-detail .step");
         assertThat(steps.locator(".operation")).hasText(JOURNEY.toArray(String[]::new));
         assertThat(steps.nth(0).locator(".output")).hasText("$response.body#/id → orderId");
         assertThat(page.locator("#workflow-variants li")).hasText(new String[]{
               "POST /orders → GET /orders/{orderId} · 4 sessions",
               "POST /orders → POST /orders/{orderId}/payments → GET /orders/{orderId} · 2 sessions, 2 by trace_id only"});
         screenshot(page, "workflows-from-traffic");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Preview").setExact(true)).click();
         assertThat(page.locator("#workflow-checks [data-check='arazzo-1.1'] .outcome")).hasText("Passed");
         assertThat(page.locator("#workflow-document")).containsText("x-foundry-correlation: x-correlation-id");
         Download download = page.waitForDownload(() -> page.locator("#download-workflow").click());
         assertEquals("traffic-createorder.arazzo.yaml", download.suggestedFilename());
         String file = Files.readString(download.path(), StandardCharsets.UTF_8);
         assertFalse(file.contains("c0ffee") || file.contains("ORD-0") || file.contains("PAY-0"), file);
      }
   }

   // AC-02 on the Workflows screen: trace_id alone correlates, « Needs review »
   @Test
   void aJourneyOnlyTraceIdCorrelatesNeedsReview() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = workflowsScreen(claire, "en");
         page.locator("#correlation-header").fill("x-journey-id");
         build(page);

         Locator documents = page.locator("#workflow-documents tbody tr");
         assertThat(documents.locator(".built-from")).hasText("Traffic · trace_id only · 2 sessions");
         assertThat(documents.locator(".status")).hasText("! Needs review");
         assertThat(page.locator("#needs-review")).hasText("Needs review: correlated by trace_id only");
         assertThat(page.locator("#workflow-detail .step")).hasCount(3);
         screenshot(page, "workflows-from-traffic-needs-review");
      }
   }

   // E1.21: the screen in French, zone 4
   @Test
   void theCorrelationSpeaksFrench() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = workflowsScreen(claire, "fr");
         assertThat(page.locator("#workflow-correlation")).containsText("Proposé · à décider");
         assertThat(page.locator("#workflow-correlation"))
               .containsText("Se rabattre sur trace_id quand l'en-tête manque");
         screenshot(page, "workflows-correlation-fr");
      }
   }

   private static void build(Page page) {
      page.locator("#build-from-traffic").click();
      page.locator("#traffic-contract").setInputFiles(CorrelatedExports.resource(CONTRACT));
      page.locator("#build-traffic-workflows").click();
   }

   private Page workflowsScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Workflows").setExact(true)).click();
      return page;
   }
}
