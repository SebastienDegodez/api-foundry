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
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.net.URL;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * Story « Voir les écarts au niveau du champ » in a browser (E2.9, E2.11; PRD
 * §19, Contract vs traffic, zones 2 and 3, and Divergence detail, zones 1 to
 * 4): once divergence-team's Collector exported 40 creations of an order
 * ({@link FieldDivergencesSources}), Inès filters the divergences of her
 * contract, breaking or not, and opens those of {@code POST /orders}: field by
 * field, what the contract declares, what the traffic shows, the impact, and
 * the traces that prove it. The screenshots land in {@code target/screenshots}.
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = FieldDivergencesSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "divergence-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class FieldDivergencesJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   @BeforeEach
   void theCollectorExportedTheCreations() {
      FieldDivergencesSources.exported(receiver.port());
   }

   // AC-01, AC-02 and AC-03 on the Contract vs traffic screen, zones 2 and 3
   @Test
   void AC01_AC02_AC03_inesFiltersTheDivergencesOfHerContract() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "en");

         Locator filters = page.locator("#divergence-filters button");
         assertThat(filters).hasText(new String[]{"All 3", "Breaking 2", "Non-breaking 1"});
         Locator rows = page.locator("#divergence-list tbody tr.divergence");
         assertThat(rows.locator(".finding")).hasText(new String[]{"customer.email absent in 37 of 40 calls",
               "header x-request-id present in 40 of 40 calls, not declared",
               "status returns SHIPPED, not in the enum"});
         assertThat(rows.locator(".impact"))
               .hasText(new String[]{"✕ Breaking", "! Non-breaking", "✕ Breaking for clients"});
         assertThat(rows.locator(".level")).hasText(new String[]{"Error", "Info", "Error"});
         assertThat(rows.locator(".operation")).hasText(new String[]{"POST /orders", "POST /orders", "POST /orders"});
         assertThat(page.locator("#divergence-list")).not().containsText("GET /orders/{orderId}");
         screenshot(page, "field-divergences-list");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Breaking 2")).click();
         assertThat(rows).hasCount(2);
         assertThat(page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Breaking 2")))
               .hasAttribute("aria-pressed", "true");
      }
   }

   // AC-01, AC-02 and AC-03 on the Divergence detail, zones 1 to 4
   @Test
   void AC01_AC02_AC03_inesReadsTheFieldLevelDifferencesAndTheirEvidence() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "en");
         page.getByRole(AriaRole.BUTTON,
               new Page.GetByRoleOptions().setName("Review POST /orders of Order API 1.3").setExact(true)).first()
               .click();

         Locator detail = page.locator("#divergence-detail");
         assertThat(detail.locator(".heading .operation")).hasText("POST /orders");
         assertThat(detail.locator(".heading .impact")).hasText("✕ Breaking");
         assertThat(detail.locator(".chips")).containsText("40 calls observed");
         Locator differences = detail.locator("#field-differences tbody tr");
         assertThat(differences.locator(".field"))
               .hasText(new String[]{"request · customer.email", "201 · header x-request-id", "201 · status"});
         assertThat(differences.locator(".declared"))
               .hasText(new String[]{"required, string (email)", "not declared", "enum PENDING, PAID"});
         assertThat(differences.locator(".observed")).hasText(
               new String[]{"absent in 37 of 40 calls", "present in 40 of 40 calls", "also SHIPPED in 12 calls"});
         assertThat(differences.locator(".impact"))
               .hasText(new String[]{"✕ Breaking", "! Non-breaking", "✕ Breaking for clients"});
         assertThat(differences.locator(".level")).hasText(new String[]{"Error", "Info", "Error"});
         Locator evidence = detail.locator("#observed-traffic li[data-field='customer.email']");
         assertThat(evidence.locator(".trace"))
               .hasText(new String[]{"00000000…000001", "00000000…000002", "00000000…000003"});
         assertThat(evidence).containsText("and 34 more");
         assertThat(detail.locator("#declared-contract")).containsText("enum PENDING, PAID");
         screenshot(page, "field-divergences-detail");
      }
   }

   // E1.21: the screen and its detail in French
   @Test
   void theDivergencesSpeakFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = screen(ines, "fr");
         assertThat(page.locator("#divergence-filters button"))
               .hasText(new String[]{"Tous 3", "Cassants 2", "Non cassants 1"});
         assertThat(page.locator("#divergence-list tbody tr.divergence .finding").first())
               .hasText("customer.email absent dans 37 appels sur 40");
         screenshot(page, "field-divergences-list-fr");
         page.getByRole(AriaRole.BUTTON,
               new Page.GetByRoleOptions().setName("Examiner POST /orders de Order API 1.3").setExact(true)).first()
               .click();
         assertThat(page.locator("#field-differences tbody tr .observed").first())
               .hasText("absent dans 37 appels sur 40");
         screenshot(page, "field-divergences-detail-fr");
      }
   }

   private Page screen(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON,
            new Page.GetByRoleOptions().setName("en".equals(language) ? "Contract vs traffic" : "Contrat vs trafic"))
            .click();
      return page;
   }
}
