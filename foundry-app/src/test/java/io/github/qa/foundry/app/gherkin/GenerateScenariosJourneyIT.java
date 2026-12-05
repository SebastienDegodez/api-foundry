package io.github.qa.foundry.app.gherkin;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.row;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.Request;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * Story « Joindre des scénarios Gherkin depuis Générer » in a browser (#197,
 * EP-008-S02; E1.3, E1.11; PRD §19 Générer zones 2, 3 and 5): Lina, of
 * {@code qa-team}, picks Claims API 0.9 at step 1 of the standalone page,
 * attaches {@code claims.feature} at step 2 and generates; a file that is not
 * Gherkin is refused with its cause and never sent; zones 2 and 3 describe the
 * inputs of each generation and the protocols. One test per acceptance
 * criterion; the screenshots of the screen, light and dark, English and French
 * set through the pickers of the shell, land in {@code target/screenshots}.
 */
@QuarkusTest
@TestSecurity(user = "Lina", roles = "qa-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class GenerateScenariosJourneyIT {
   private static final String CLAIMS_FEATURE = "claims.feature";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Scénarios joints: la proposition reprend les exemples des
   // scénarios avec leur origine
   @Test
   void AC01_theAttachedScenariosGiveTheirExamplesWithTheirOrigin() {
      try (BrowserContext linas = screenshots()) {
         Page page = generateScreen(linas.newPage(), "en", "paper");
         attach(page, ReferenceDatasets.path(GenerateScenariosApiIT.CLAIMS_FEATURE));

         Locator attached = page.locator("#scenario-files [data-feature='" + CLAIMS_FEATURE + "']");
         assertThat(attached.locator(".feature-summary")).hasText("3 scenarios · linked to 3 operations");
         assertThat(attached.locator("input[type=checkbox]")).isChecked();
         screenshot(page, "generate-scenarios-en-light");
         page.locator("#theme").selectOption("deep-ink");
         screenshot(page, "generate-scenarios-en-dark");
         page.locator("#language").selectOption("fr");
         assertThat(attached.locator(".feature-summary")).hasText("3 scénarios · reliés à 3 opérations");
         screenshot(page, "generate-scenarios-fr-dark");
         page.locator("#theme").selectOption("paper");
         screenshot(page, "generate-scenarios-fr-light");

         Request sent = page.waitForRequest("**/api/proposals/scenarios", () -> page.locator("#generate").click());
         assertEquals("POST", sent.method());
         assertThat(row(page, "POST /claims", "declarer-un-sinistre-1")).isVisible();
         assertThat(row(page, "GET /claims/{claimId}", "consulter-un-sinistre-1")).isVisible();
         assertThat(row(page, "POST /claims/{claimId}/close", "clore-un-sinistre")).isVisible();
      }
   }

   // AC-02 — Fichier refusé: la cause est affichée et le fichier n'est pas
   // envoyé; la génération sans scénario reste possible
   @Test
   void AC02_aFileThatIsNotGherkinIsRefusedWithItsCauseAndNotSent() {
      try (BrowserContext linas = screenshots()) {
         Page page = generateScreen(linas.newPage(), "fr", "paper");
         attach(page, ReferenceDatasets.path(GenerateScenariosApiIT.CONTRACT));

         Locator refused = page.locator("#scenario-files [data-feature='claims-api-0.9.yaml']");
         assertThat(refused.locator(".feature-refusal"))
               .hasText("claims-api-0.9.yaml ne contient aucun scénario Gherkin lisible : il ne sera pas envoyé.");
         assertThat(refused.locator("input[type=checkbox]")).hasCount(0);
         screenshot(page, "generate-scenarios-refused-fr-light");

         Request sent = page.waitForRequest("**/api/proposals", () -> page.locator("#generate").click());
         assertEquals(List.of(), sent.postDataBuffer() == null ? List.of() : features(sent));
         assertThat(page.locator("#items > li").first()).isVisible();
      }
   }

   // AC-03 — Zones 2 et 3: les entrées de chaque génération et les protocoles
   // pris en charge, plus de « coming next »
   @Test
   void AC03_zonesTwoAndThreeDescribeTheInputsAndTheProtocols() {
      try (BrowserContext linas = screenshots()) {
         Page page = linas.newPage();
         page.navigate(index + "#generate");
         page.locator("#language").selectOption("en");

         Locator needs = page.locator("#generation-needs");
         assertThat(needs.locator("h3")).hasText("What each one needs");
         assertThat(needs.locator("tbody tr")).hasCount(8);
         assertThat(needs.locator("tbody tr").nth(2).locator("td")).hasText(new String[]{"Examples from Gherkin",
               "required", "required", "—", "no", "APIExamples file, scenario per example"});
         Locator protocols = page.locator("#protocols");
         assertThat(protocols.locator("h3")).hasText("Protocols");
         assertThat(protocols.locator("tbody tr .protocol"))
               .hasText(new String[]{"REST", "GRAPHQL", "EVENT", "GRPC", "A2A"});
         assertThat(protocols.locator("tbody tr").first().locator(".phase")).hasText("T1");
         assertThat(page.locator(".generate .coming")).hasCount(0);

         page.locator("#language").selectOption("fr");
         assertThat(needs.locator("h3")).hasText("Ce que chaque génération demande");
         assertThat(protocols.locator("tbody tr").last().locator(".phase")).hasText("Plus tard");
      }
   }

   /**
    * A browser of the journey's own, as DESIGN.md takes screenshots: 1440 px wide,
    * scale 2.
    */
   private BrowserContext screenshots() {
      return context.browser().newContext(new com.microsoft.playwright.Browser.NewContextOptions()
            .setViewportSize(1440, 900).setDeviceScaleFactor(2));
   }

   private Page generateScreen(Page page, String language, String theme) {
      page.navigate(index + "#generate");
      page.locator("#language").selectOption(language);
      page.locator("#theme").selectOption(theme);
      page.locator("#contract").setInputFiles(ReferenceDatasets.path(GenerateScenariosApiIT.CONTRACT));
      assertThat(page.locator("#overview")).containsText("Claims API 0.9");
      return page;
   }

   private static void attach(Page page, java.nio.file.Path file) {
      page.locator("#features").setInputFiles(file);
   }

   private static List<String> features(Request sent) {
      String body = new String(sent.postDataBuffer(), java.nio.charset.StandardCharsets.ISO_8859_1);
      return body.contains("name=\"features\"") ? List.of("features") : List.of();
   }
}
