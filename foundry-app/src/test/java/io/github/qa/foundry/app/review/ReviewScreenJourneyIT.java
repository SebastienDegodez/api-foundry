package io.github.qa.foundry.app.review;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.row;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import java.util.regex.Pattern;
import org.junit.jupiter.api.Test;

/**
 * Story « Accepter, corriger ou rejeter les exemples dans l'IHM » in a browser
 * (E5.1; PRD §19, Revue des exemples, zones 1 to 6): Claire generates the
 * examples of API Pastry 2.0 with its boundary values, then accepts, corrects
 * and rejects them on the Review screen of the web component
 * {@code <microcks-foundry>}. One test per acceptance criterion; AC-03 is
 * {@link ReviewParityJourneyIT}.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ReviewScreenJourneyIT {
   static final String CONTRACT = "reference/api-pastry-2.0-dictionaries/api-pastry-2.0.yaml";
   private static final Pattern TIME = Pattern.compile("\\d{2}:\\d{2}");
   private static final String REJECTED_RED = "rgb(180, 35, 24)";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Accepter (FR-501): « Millefeuille found » accepté en un clic →
   // « accepté par Claire · 10:42 »
   @Test
   void AC01_claireAcceptsAPendingExampleInOneClick() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         page.navigate(index + "#generate");
         page.getByLabel("Language").selectOption("fr");
         page.getByLabel("Contrat", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(CONTRACT));
         page.getByLabel("Valeurs limites").check();
         screenshot(page, "generate");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Générer les exemples")).click();

         Locator millefeuille = row(page, "GET /pastry/{name}", "nominal");
         assertThat(millefeuille.locator(".verdict")).hasCount(0);
         millefeuille.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accepter").setExact(true))
               .click();

         assertThat(millefeuille.locator(".verdict"))
               .hasText(Pattern.compile("^Accepté par Claire · " + TIME.pattern() + "$"));
         assertThat(millefeuille.getByRole(AriaRole.BUTTON,
               new Locator.GetByRoleOptions().setName("Accepter").setExact(true))).hasCount(0);
         assertThat(row(page, "PATCH /pastry/{name}", "nominal").getByRole(AriaRole.BUTTON,
               new Locator.GetByRoleOptions().setName("Accepter").setExact(true))).isVisible();
      }
   }

   // AC-02 — Corriger puis rejeter (FR-501): « Price at minimum » corrigé de
   // 0.01 à 0.10, accepté; un autre exemple rejeté avec le motif « doublon »
   @Test
   void AC02_claireCorrectsOneExampleThenAcceptsItAndRejectsAnotherWithItsReason() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         page.navigate(index + "#generate");
         page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(CONTRACT));
         page.getByLabel("Boundary values").check();
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();

         Locator minimum = row(page, "PATCH /pastry/{name}", "boundary.values price 0.01");
         minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Edit").setExact(true)).click();
         minimum.getByLabel("request.body.price").fill("0.10");
         minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Save the correction")).click();

         assertThat(minimum.locator(".corrected")).hasText("Corrected");
         assertThat(minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accept").setExact(true)))
               .isEnabled();
         minimum.locator(".item-name").click();
         assertThat(page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Why this example"))
               .locator(".values li").filter(new Locator.FilterOptions().setHasText("request.body.price")))
               .hasText("request.body.price = 0.10 (corrected by the reviewer)");
         assertThat(page
               .getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Preview · boundary.values price 0.01"))
               .locator("pre.example-summary")).containsText("\"price\": 0.10");

         minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accept").setExact(true)).click();
         assertThat(minimum.locator(".verdict"))
               .hasText(Pattern.compile("^Accepted by Claire · " + TIME.pattern() + "$"));

         Locator duplicate = row(page, "PATCH /pastry/{name}", "nominal");
         duplicate.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Reject").setExact(true)).click();
         duplicate.getByLabel("Reason").fill("doublon");
         duplicate.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Reject with this reason"))
               .click();

         assertThat(duplicate.locator(".verdict"))
               .hasText(Pattern.compile("^Rejected by Claire · " + TIME.pattern() + "$"));
         assertThat(duplicate.locator(".verdict")).hasCSS("color", REJECTED_RED);
         assertThat(duplicate.locator(".reason")).hasText("Reason: doublon");
         assertThat(page.locator("#pending")).containsText("1 accepted");
         assertThat(page.locator("#pending")).containsText("1 rejected");
         screenshot(page, "review");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Preview").setExact(true)).click();
         assertThat(page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Preview before delivery"))
               .locator("#preview-checks tbody tr")).hasCount(6);
         screenshot(page, "preview");
      }
   }
}
