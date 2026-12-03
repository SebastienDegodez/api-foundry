package io.github.qa.foundry.app.traffic;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.net.URL;
import java.util.regex.Pattern;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * Story « Transformer un trafic OTLP en exemples candidats » in a browser
 * (E2.1, E2.2, E2.3, E2.7; PRD §19, Sources, zones 1, 3 and 4): once the pastry
 * session of the preproduction reached Foundry, Karim opens the Sources screen
 * of the web component {@code <microcks-foundry>}, reads that the listener
 * receives, its report, his team token masked, the alias his team configured
 * and the candidates API Pastry received, then opens them for review. The
 * screenshots land in {@code target/screenshots}. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = SourcesJourneySources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class SourcesJourneyIT {
   private static boolean exported;

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   @BeforeEach
   void exportThePastrySessionOnce() {
      if (!exported) {
         assertEquals(200,
               OtlpExports.export(receiver.port(), OtlpExports.PAYMENTS_TOKEN, OtlpExports.session()).statusCode());
         exported = true;
      }
   }

   // AC-01 to AC-03: zone 3, the listener, its token, its aliases and its
   // report; zone 4, the configuration of a standard Collector
   @Test
   void AC01_AC03_karimReadsThatTheListenerReceivesAndItsReport() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(karim, "en");

         assertThat(page.getByRole(AriaRole.HEADING, new Page.GetByRoleOptions().setName("Sources"))).isVisible();
         Locator listener = page.locator("#traffic-listener");
         assertThat(listener.locator("#reception-status")).hasText("Receiving");
         assertThat(listener.locator("#reception-report"))
               .hasText("12 exchanges · 30 spans ignored · 1 incomplete · kept 7 days");
         assertThat(listener.locator("#team-token")).hasText("fdy_••••••••3f2a");
         assertThat(listener.locator("#aliases")).hasText("Aliases: response_body");
         assertThat(listener.locator(".protocols input:checked")).hasCount(1);
         assertThat(page.locator("#collector-configuration pre"))
               .containsText("endpoint: https://foundry.preprod.local:4318");
         assertThat(page.locator("#collector-configuration pre")).containsText("x-foundry-token: ${env:FOUNDRY_TOKEN}");
         assertThat(page.locator("#traffic-candidates .candidate .count")).hasText("12 candidates on 1 operation");
         screenshot(page, "sources");
      }
   }

   // AC-04 — Exemples candidats: API Pastry, a common API, opened for review
   @Test
   void AC04_karimOpensTheCandidatesOfApiPastryAndReviewsThem() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(karim, "en");
         Locator pastry = page.locator("#traffic-candidates .candidate")
               .filter(new Locator.FilterOptions().setHasText("API Pastry 2.0"));
         assertThat(pastry.locator(".count")).hasText("12 candidates on 1 operation");
         assertThat(pastry.locator(".common")).hasText("common API: every team may change it");

         pastry.getByRole(AriaRole.BUTTON).click();

         assertThat(ReviewScreen.row(page, "GET /pastry/{name}", "traffic-1")).isVisible();
         assertThat(page.locator("#items > li")).hasCount(12);
         assertThat(page.locator(".note")
               .filter(new Locator.FilterOptions().setHasText(Pattern.compile("common API API Pastry 2.0"))))
               .isVisible();
         screenshot(page, "sources-traffic-candidates-review");
      }
   }

   // E1.21: the screen in French
   @Test
   void theSourcesScreenSpeaksFrench() {
      try (BrowserContext karim = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(karim, "fr");

         assertThat(page.locator("#reception-status")).hasText("Réception en cours");
         assertThat(page.locator("#reception-report"))
               .hasText("12 échanges · 30 spans ignorés · 1 incomplets · conservés 7 jours");
         assertThat(page.locator("#traffic-candidates .candidate .count")).hasText("12 candidats sur 1 opération");
         screenshot(page, "sources-fr");
      }
   }

   private Page sourcesScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Sources")).click();
      return page;
   }
}
