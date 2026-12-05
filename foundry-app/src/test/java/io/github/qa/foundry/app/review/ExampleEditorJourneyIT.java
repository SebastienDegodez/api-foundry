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
 * Story « Éditer un exemple avec validation du schéma en direct » in a browser
 * (E5.5; PRD §19, Revue des exemples, zones 3 and 4): Claire edits « Price at
 * minimum » of API Pastry 2.0 on the Review screen of the web component
 * {@code <microcks-foundry>}; each keystroke is held against the schema of the
 * contract, the refusal shows under its field with its reason and the example
 * cannot be accepted while a value is refused. One test per acceptance
 * criterion.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ExampleEditorJourneyIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";
   private static final Pattern TIME = Pattern.compile("\\d{2}:\\d{2}");

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Valeur valide (FR-505): price passé de 0.01 à 0.10 → validation
   // verte, bouton « Accepter » actif
   @Test
   void AC01_aPriceOfZeroPointTenPassesAtOnceAndTheExampleCanBeAccepted() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         Locator minimum = editing(page, "en");

         minimum.getByLabel("request.body.price").fill("0.10");

         Locator field = minimum.locator(".field").filter(new Locator.FilterOptions().setHasText("request.body.price"));
         assertThat(field.locator(".conformance")).hasText("✓ Conforms to the contract");
         assertThat(minimum.getByLabel("request.body.price")).hasAttribute("aria-invalid", "false");
         assertThat(minimum.locator(".class-subtitle")).hasText("price = 0.01 → 0.10");
         assertThat(page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Preview · " + MINIMUM))
               .locator("pre.example-summary")).containsText("\"price\": 0.10");
         Locator accept = minimum.getByRole(AriaRole.BUTTON,
               new Locator.GetByRoleOptions().setName("Accept").setExact(true));
         assertThat(accept).isEnabled();
         screenshot(page, "review-editor-valid");

         accept.click();

         assertThat(minimum.locator(".verdict"))
               .hasText(Pattern.compile("^Accepted by Claire · " + TIME.pattern() + "$"));
         assertThat(minimum.locator(".corrected")).hasText("Corrected");
      }
   }

   // AC-02 — Valeur hors contrat (FR-505): size passé à XL → refusé en direct,
   // « hors de l'enum S, M, L », l'exemple ne peut pas être accepté
   @Test
   void AC02_aSizeOfXlIsRefusedAtOnceWithItsReasonAndTheExampleCannotBeAccepted() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         Locator minimum = editing(page, "en");

         Locator size = minimum.getByLabel("request.body.size");
         size.selectText();
         size.pressSequentially("XL");

         Locator field = minimum.locator(".field").filter(new Locator.FilterOptions().setHasText("request.body.size"));
         assertThat(field.locator(".conformance")).hasText("outside the enum S, M, L");
         assertThat(size).hasAttribute("aria-invalid", "true");
         assertThat(page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Preview · " + MINIMUM))
               .locator("pre.example-summary")).containsText("\"size\": \"XL\"");
         assertThat(minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accept").setExact(true)))
               .isDisabled();
         assertThat(minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Save the correction")))
               .isDisabled();
         screenshot(page, "review-editor-refused");

         page.evaluate("document.documentElement.dataset.theme = 'deep-ink'");
         assertThat(size).hasCSS("background-color", "rgb(26, 43, 69)");
         assertThat(field.locator(".conformance")).hasCSS("color", "rgb(255, 138, 128)");
         screenshot(page, "review-editor-refused-deep-ink");
         page.evaluate("delete document.documentElement.dataset.theme");

         size.fill("M");
         assertThat(field.locator(".conformance")).hasText("✓ Conforms to the contract");
         assertThat(minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accept").setExact(true)))
               .isEnabled();
      }
   }

   // AC-03 — Champ obligatoire vidé (FR-505): name vidé alors qu'obligatoire →
   // refusé en direct, « champ obligatoire »
   @Test
   void AC03_anEmptiedRequiredNameIsRefusedAsARequiredField() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         Locator minimum = editing(page, "fr");

         minimum.getByLabel("request.body.name").fill("");

         Locator field = minimum.locator(".field").filter(new Locator.FilterOptions().setHasText("request.body.name"));
         assertThat(field.locator(".conformance")).hasText("champ obligatoire");
         assertThat(
               minimum.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Accepter").setExact(true)))
               .isDisabled();
         screenshot(page, "review-editor-required");
      }
   }

   /**
    * The Review screen of a fresh proposal, « Price at minimum » in the editor.
    */
   private Locator editing(Page page, String language) {
      page.navigate(index + "#generate");
      page.locator("#language").selectOption(language);
      page.locator("#contract").setInputFiles(ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT));
      page.locator("input[name=technique][value=boundary-values]").check();
      page.locator("#generate").click();
      Locator minimum = row(page, OPERATION, MINIMUM);
      minimum.locator(".item-name").click();
      minimum
            .getByRole(AriaRole.BUTTON,
                  new Locator.GetByRoleOptions().setName(language.equals("fr") ? "Corriger" : "Edit").setExact(true))
            .click();
      return minimum;
   }
}
