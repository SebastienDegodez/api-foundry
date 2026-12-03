package io.github.qa.foundry.app.audit;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.equalTo;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.assertions.LocatorAssertions;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.Test;

/**
 * The compatibility of a corrected contract, through the HTTP resource and in a
 * browser (E1.14, E1.12; PRD §19, Prévisualisation avant PR, zones 2 and 3):
 * the audit of Shipping API 1.3.0 corrects its shipping address to a schema
 * that requires a street and a city, so its clients that send another address
 * break: {@code diff.classifier v1} marks it breaking and suggests 2.0.0.
 * Shipping API is read in a Microcks of its own ({@link CompatibilitySources}).
 * The Gherkin scenarios of contract-compatibility.feature prove every
 * acceptance criterion at the use-case level; the screenshots land in
 * {@code target/screenshots}. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = CompatibilitySources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ContractCompatibilityJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — a breaking change is marked by diff.classifier v1, with the major
   // version suggested
   @Test
   void AC01_theBreakingCorrectionIsMarkedWithItsMajorVersion() {
      String contract = given().post("/api/audits").then().statusCode(200).extract().jsonPath()
            .getString("contracts.find { it.apiName == 'Shipping API' }.key");

      given().queryParam("contract", contract).get("/api/audits/correction").then().statusCode(200)
            .body("compatibility.algorithm", equalTo("diff.classifier v1"))
            .body("compatibility.compatibility", equalTo("breaking"))
            .body("compatibility.currentVersion", equalTo("1.3.0"))
            .body("compatibility.suggestedVersion", equalTo("2.0.0"))
            .body("compatibility.changes.verdict", contains("breaking", "breaking", "risky"))
            .body("compatibility.changes.kind", contains("required", "required", "unresolved"))
            .body("compatibility.changes[0].location", contains("body", "destination", "street")).body("body",
                  containsLine("Compatibility (diff.classifier v1): Breaking, version `1.3.0` → `2.0.0` suggested."));
   }

   // AC-01 in the preview: the alert, the file and why each change breaks
   @Test
   void AC01_inesIsAlertedOfTheBreakingChangeInThePreview() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = preview(ines, "en", "Run audit", "Preview diff and open PR");

         assertThat(page.locator("#compatibility-alert")).hasAttribute("role", "alert");
         assertThat(page.locator("#compatibility-alert")).containsText("✕ Breaking · version 1.3.0 → 2.0.0 suggested");
         assertThat(page.locator("#file-compatibility")).hasText("Breaking · version 1.3.0 → 2.0.0 suggested");
         assertThat(page.locator("#correction .chip").first()).containsText("diff.classifier v1");
         assertThat(page.locator("#compatibility-changes li .message"))
               .hasText(new String[]{"destination.street now required", "destination.city now required",
                     "destination now resolved (#/components/schemas/Adress named nothing): check its consumers"});
         assertThat(page.locator("#compatibility-changes li .change-verdict"))
               .hasText(new String[]{"✕ Breaking", "✕ Breaking", "! Risky for clients"});
         assertThat(page.locator("#compatibility-changes li .where").first()).hasText("· POST /shipments · request");
         screenshot(page, "contract-compatibility-breaking");
      }
   }

   // AC-01 field by field (PRD §19, Détail d'un écart, zones 1 and 2): the
   // operation with its « ✕ Breaking » chip, then each field with what the
   // current and the fixed contract say of it, and its impact
   @Test
   void AC01_inesReadsTheBreakingChangesFieldByField() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = preview(ines, "en", "Run audit", "Preview diff and open PR");
         page.locator("#differences-link").click();

         Locator operation = page.locator("#differences article");
         assertThat(operation).hasCount(1);
         assertThat(operation.locator(".operation-name")).hasText("POST /shipments");
         assertThat(operation.locator(".verdict-chip")).hasText("✕ Breaking");
         assertThat(operation.locator(".field")).hasText(
               new String[]{"request · destination.street", "request · destination.city", "request · destination"});
         assertThat(operation.locator(".contract")).hasText(
               new String[]{"optional", "optional", "points to #/components/schemas/Adress, which names nothing"});
         assertThat(operation.locator(".proposed")).hasText(new String[]{"required", "required", "resolved"});
         assertThat(operation.locator(".impact"))
               .hasText(new String[]{"✕ Breaking", "✕ Breaking", "! Risky for clients"});
         screenshot(page, "contract-compatibility-differences");
      }
   }

   // E1.21: the alert in French
   @Test
   void theCompatibilitySpeaksFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = preview(ines, "fr", "Lancer l'audit", "Prévisualiser le diff et ouvrir la PR");

         assertThat(page.locator("#compatibility-alert")).containsText("✕ Cassant · version 1.3.0 → 2.0.0 suggérée");
         assertThat(page.locator("#compatibility-changes li .message").first())
               .hasText("destination.street devient requis");
         screenshot(page, "contract-compatibility-breaking-fr");

         page.locator("#differences-link").click();
         assertThat(page.locator("#differences .verdict-chip")).hasText("✕ Cassant");
         assertThat(page.locator("#differences th"))
               .hasText(new String[]{"Champ", "Contrat actuel", "Contrat corrigé", "Impact"});
         assertThat(page.locator("#differences .contract").first()).hasText("facultatif");
      }
   }

   private Page preview(BrowserContext browser, String language, String run, String previewName) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Audit")).click();
      Locator button = page.locator(".audit .actions button");
      assertThat(button).hasText(run);
      button.click();
      assertThat(button).hasText(run, new LocatorAssertions.HasTextOptions().setTimeout(60_000));
      Locator open = page.locator("#fix").getByRole(AriaRole.BUTTON,
            new Locator.GetByRoleOptions().setName(previewName));
      assertThat(open).isEnabled();
      open.click();
      assertThat(page.locator("#compatibility-heading")).containsText("diff.classifier v1");
      return page;
   }

   private static org.hamcrest.Matcher<String> containsLine(String line) {
      return org.hamcrest.Matchers.containsString("\n" + line + "\n");
   }
}
