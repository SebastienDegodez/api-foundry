package io.github.qa.foundry.app.traffic;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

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
 * Story « Rattacher chaque flux à son contrat » in a browser (E2.4; PRD §19,
 * Sources, zone 2, and Contract vs traffic, zones 1, 4 and 5): once
 * binding-team's Collector exported its flows ({@link FlowBindingSources}),
 * Inès reads on the Sources screen each contract with its primary source,
 * Microcks as her team designates it, its secondary source and the names that
 * bind flows to it; on the Contract vs traffic screen, the repository's copy of
 * Order API compared with its primary, and the traffic no contract claims, with
 * the line that would bind it. The screenshots land in
 * {@code target/screenshots}. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = FlowBindingSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "binding-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class FlowBindingJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   @BeforeEach
   void theCollectorExportedItsFlows() {
      FlowBindingSources.exported(receiver.port());
   }

   // AC-01, AC-02 and AC-03 on the Sources screen, zone 2
   @Test
   void AC01_AC03_inesReadsTheSourcesAndTheTrafficMappingOfEachContract() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "en", "Sources");

         Locator order = page.locator("#source-contracts tr[data-api='Order API 1.3']");
         assertThat(order.locator(".primary-source")).hasText("Microcks · Order API-1.3.yaml");
         assertThat(order.locator(".secondary-source .chip")).hasText("git · openapi.yaml");
         assertThat(order.locator(".mapping code"))
               .hasText(new String[]{"service.name = order-api", "label foundry-service-name = orders-svc"});
         assertThat(order.locator(".mapping .bound li")).hasText("orders-svc · 2 exchanges");
         Locator payment = page.locator("#source-contracts tr[data-api='Payment API 2.1']");
         assertThat(payment.locator(".secondary-source")).hasText("—");
         assertThat(payment.locator(".mapping code"))
               .hasText(new String[]{"service.name = payment-api", "mappings.yaml: checkout-svc"});
         assertThat(page.locator("#source-contracts tr[data-api='Shop API 1.0']")).hasCount(0);
         page.locator("#source-contracts").scrollIntoViewIfNeeded();
         screenshot(page, "flow-binding-sources");
      }
   }

   // AC-03, the secondary compared, and AC-04, the unmatched traffic with its
   // host and the line that would bind it
   @Test
   void AC03_AC04_inesComparesTheSecondaryAndBindsAnUnmatchedFlow() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "en", "Contract vs traffic");

         Locator secondary = page.locator("#secondary-sources li[data-api='Order API 1.3']");
         assertThat(secondary.locator(".chip")).hasText("git · openapi.yaml");
         assertThat(secondary.locator(".against")).hasText("against Microcks · Order API-1.3.yaml");
         Locator unmatched = page.locator("#unmatched-traffic tbody tr.flow");
         assertThat(unmatched.locator(".service")).hasText(new String[]{"basket-svc", "loyalty-svc"});
         assertThat(page.locator("#unmatched-traffic tr[data-service='loyalty-svc'] .host"))
               .hasText("loyalty.preprod.local");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Add a mapping for loyalty-svc")).click();
         page.locator("#mapping-api").selectOption("1");
         assertThat(page.locator("#mapping-snippet"))
               .hasText("traffic:\n  - service: \"loyalty-svc\"\n    api: \"Payment API\"\n    version: \"2.1\"");
         screenshot(page, "flow-binding-divergences");
      }
   }

   // E1.21: both screens in French
   @Test
   void theScreensSpeakFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "fr", "Sources");
         assertThat(page.locator("#source-contracts-title")).hasText("Contrats");
         assertThat(page.locator("#source-contracts tr[data-api='Order API 1.3'] .mapping .bound li"))
               .hasText("orders-svc · 2 échanges");
         screenshot(page, "flow-binding-sources-fr");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Contrat vs trafic")).click();
         assertThat(page.locator("#unmatched-traffic-title")).hasText("Trafic non rattaché");
         page.getByRole(AriaRole.BUTTON,
               new Page.GetByRoleOptions().setName("Ajouter un rattachement pour loyalty-svc")).click();
         assertThat(page.locator("#mapping-snippet")).containsText("service: \"loyalty-svc\"");
         screenshot(page, "flow-binding-divergences-fr");
      }
   }

   private Page screen(BrowserContext browser, String language, String tab) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName(tab)).click();
      return page;
   }
}
