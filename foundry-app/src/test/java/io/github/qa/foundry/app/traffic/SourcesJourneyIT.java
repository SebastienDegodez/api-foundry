package io.github.qa.foundry.app.traffic;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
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
import jakarta.inject.Inject;
import java.net.URL;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * Story « Transformer un trafic OTLP en exemples candidats » in a browser
 * (E2.1, E2.2, E2.3, E2.7; PRD §19, Sources, zones 1, 3 and 4): once the
 * preproduction traffic of audit-team reached Foundry, Inès opens the Sources
 * screen of the web component {@code <microcks-foundry>}, reads that the
 * listener receives, its report and her team token masked, sees the candidates
 * of Order API 1.3, the team's own API, and those of Payment API 2.1, whose
 * owner is unknown and which she cannot propose, then opens Order API's for
 * review. The screenshots land in {@code target/screenshots}. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = JourneyApiSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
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
   void exportTheTrafficOnce() {
      if (!exported) {
         assertEquals(200, OtlpExports
               .export(receiver.port(), OtlpExports.AUDIT_TOKEN, OtlpExports.export(TrafficCandidatesApiIT.CALLS, 2))
               .statusCode());
         exported = true;
      }
   }

   // AC-01 to AC-03: zone 3, the listener, its token and its report; zone 4,
   // the configuration of a standard Collector; API ownership rule: the team's
   // own APIs first, a common API proposed with a warning, another team's API
   // read only
   @Test
   void AC01_AC03_inesReadsThatTheListenerReceivesAndItsReport() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(ines, "en");

         assertThat(page.getByRole(AriaRole.HEADING, new Page.GetByRoleOptions().setName("Sources"))).isVisible();
         Locator listener = page.locator("#traffic-listener");
         assertThat(listener.locator("#reception-status")).hasText("Receiving");
         assertThat(listener.locator("#reception-report"))
               .hasText("5 exchanges · 2 spans ignored · 1 incomplete · kept 7 days");
         assertThat(listener.locator("#team-token")).hasText("fdy_••••••••rder");
         assertThat(listener.locator(".protocols input:checked")).hasCount(3);
         assertThat(page.locator("#collector-configuration pre"))
               .containsText("endpoint: https://foundry.preprod.local:4318");
         assertThat(page.locator("#collector-configuration pre")).containsText("x-foundry-token: ${env:FOUNDRY_TOKEN}");
         assertThat(candidate(page, "Order API 1.3").locator(".count")).hasText("2 candidates on 1 operation");
         assertThat(candidate(page, "Payment API 2.1").locator(".ownership")).hasText("common API");
         assertThat(candidate(page, "Shop API 1.0")).hasCount(0);
         screenshot(page, "sources");

         page.locator("#candidates-filter").selectOption("all");
         assertThat(candidate(page, "Payment API 2.1").locator(".ownership")).hasText("common API");
         assertThat(candidate(page, "Payment API 2.1").getByRole(AriaRole.BUTTON)).isEnabled();
         assertThat(candidate(page, "Shop API 1.0").locator(".ownership")).hasText("belongs to shop-team");
         assertThat(candidate(page, "Shop API 1.0").getByRole(AriaRole.BUTTON)).isDisabled();
         screenshot(page, "sources-all-apis");
      }
   }

   // AC-04 — Exemples candidats: Order API, the team's own, opened for review
   @Test
   void AC04_inesOpensTheCandidatesOfOrderApiAndReviewsThem() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(ines, "en");
         Locator order = candidate(page, "Order API 1.3");
         assertThat(order.locator(".count")).hasText("2 candidates on 1 operation");

         order.getByRole(AriaRole.BUTTON).click();

         assertThat(ReviewScreen.row(page, "GET /orders/{id}", "traffic-1")).isVisible();
         assertThat(page.locator("#items > li")).hasCount(2);
         assertThat(ReviewScreen.row(page, "GET /orders/{id}", "traffic-1").locator(".trace")).hasText("2 calls");
         assertThat(ReviewScreen.row(page, "GET /orders/{id}", "traffic-2").locator(".trace")).hasText("1 call");
         screenshot(page, "sources-traffic-candidates-review");
      }
   }

   // AC-03 — Collecte coupée sans effet (FR-205): the team space that
   // switched its reception off sees it so, in English and in French
   @Test
   @TestSecurity(user = "nadia", roles = "paused-team")
   void AC03_nadiaSeesThatTheReceptionOfHerTeamSpaceIsSwitchedOff() {
      try (BrowserContext nadia = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(nadia, "en");
         assertThat(page.locator("#reception-status")).hasText("Reception switched off");
         assertThat(page.locator("#reception-status")).hasClass(java.util.regex.Pattern.compile(".*\\boff\\b.*"));
         assertThat(page.locator("#reception-report"))
               .hasText("0 exchanges · 0 spans ignored · 0 incomplete · kept 7 days");
         screenshot(page, "sources-reception-off");

         Page french = sourcesScreen(nadia, "fr");
         assertThat(french.locator("#reception-status")).hasText("Réception coupée");
         screenshot(french, "sources-reception-off-fr");
      }
   }

   // E1.21: the screen in French
   @Test
   void theSourcesScreenSpeaksFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = sourcesScreen(ines, "fr");

         assertThat(page.locator("#reception-status")).hasText("Réception en cours");
         assertThat(page.locator("#reception-report"))
               .hasText("5 échanges · 2 spans ignorés · 1 incomplets · conservés 7 jours");
         assertThat(candidate(page, "Order API 1.3").locator(".count")).hasText("3 candidats sur 1 opération");
         page.locator("#candidates-filter").selectOption("all");
         assertThat(candidate(page, "Payment API 2.1").locator(".ownership")).hasText("API commune");
         assertThat(candidate(page, "Shop API 1.0").locator(".ownership")).hasText("appartient à shop-team");
         screenshot(page, "sources-fr");
      }
   }

   private static Locator candidate(Page page, String api) {
      return page.locator("#traffic-candidates .candidate").filter(new Locator.FilterOptions().setHasText(api));
   }

   private Page sourcesScreen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Sources")).click();
      return page;
   }
}
