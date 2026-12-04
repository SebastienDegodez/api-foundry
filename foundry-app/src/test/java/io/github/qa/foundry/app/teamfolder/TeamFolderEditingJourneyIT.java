package io.github.qa.foundry.app.teamfolder;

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
import java.net.URL;
import org.junit.jupiter.api.Test;

/**
 * Story « Éditer les dictionnaires et le seuil de confiance » in a browser
 * (E5.3, FR-503; PRD §19, Contexte, zones 1, 3 and 6, and Prévisualisation
 * avant PR, zones 2 to 4): Claire edits a dictionary and the confidence
 * threshold of her team on the Context screen of the web component
 * {@code <microcks-foundry>}, previews the pull request and opens it in GitHub
 * simulated by Microcks. One test per acceptance criterion; the screenshots
 * land in {@code target/screenshots}. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-qa-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class TeamFolderEditingJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Édition d'un dictionnaire (FR-503): Paris-Brest ajouté à
   // pastry-names.csv (3 → 4 valeurs), la prévisualisation ne modifie que cette
   // ligne
   @Test
   void AC01_claireAddsParisBrestAndThePreviewChangesThatLineOnly() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         Locator pastryNames = dictionary(page, "pastry-names.csv");
         assertThat(pastryNames.locator(".field")).hasText("name");
         assertThat(pastryNames.locator(".values")).hasText("3 values");
         screenshot(page, "context-dictionaries");

         pastryNames.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Edit pastry-names.csv"))
               .click();
         Locator editor = page.getByLabel("Content of pastry-names.csv");
         editor.fill("name\nMillefeuille\nEclair\nReligieuse\nParis-Brest\n");
         page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Dictionaries"))
               .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Preview the pull request")).click();

         Locator preview = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview"));
         assertThat(preview.locator(".file code")).hasText(".foundry/dictionaries/pastry-names.csv");
         assertThat(preview.locator(".file .lines")).hasText("+1 −0");
         assertThat(preview.locator("#change-diff .added")).hasText(new String[]{"+ Paris-Brest"});
         assertThat(preview.locator("#change-diff .removed")).hasCount(0);
         assertThat(preview.locator("#change-diff .unchanged")).hasCount(4);
         screenshot(page, "context-dictionary-preview");
      }
   }

   // AC-02 — Édition du seuil (FR-503): 0.80 → 0.90, la PR modifie
   // .foundry/config.yaml
   @Test
   void AC02_claireRaisesTheThresholdAndOpensThePullRequestOfTheTeamConfiguration() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         Locator threshold = page.getByRole(AriaRole.REGION,
               new Page.GetByRoleOptions().setName("Confidence threshold"));
         assertThat(threshold.locator("output")).hasText("0.80");
         threshold.getByLabel("Confidence threshold").fill("0.9");
         assertThat(threshold.locator("output")).hasText("0.90");
         threshold.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Preview the pull request"))
               .click();

         Locator preview = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview"));
         assertThat(preview.locator(".file code")).hasText(".foundry/config.yaml");
         assertThat(preview.locator("#change-diff .removed")).hasText(new String[]{"- confidenceThreshold: 0.80"});
         assertThat(preview.locator("#change-diff .added")).hasText(new String[]{"+ confidenceThreshold: 0.90"});
         assertThat(preview.getByLabel("Title")).hasValue("Modifier .foundry/config.yaml");
         preview.getByLabel("Target repository").selectOption("github:payments/order-api");
         assertThat(preview.getByLabel("Base branch")).hasValue("main");
         preview.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Open PR on GitHub")).click();

         assertThat(preview.getByRole(AriaRole.LINK,
               new Locator.GetByRoleOptions().setName("https://github.com/payments/order-api/pull/43"))).isVisible();
         screenshot(page, "context-threshold-pull-request");
      }
   }

   // AC-03 — Édition invalide refusée (FR-503): une ligne vide en 14, refusée
   // avec la ligne fautive, aucune PR préparée
   @Test
   void AC03_anEmptyLineIsRefusedWithItsNumberAndNoPullRequestIsPrepared() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         dictionary(page, "postal-codes-fr.csv")
               .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Edit postal-codes-fr.csv")).click();
         Locator editor = page.getByLabel("Content of postal-codes-fr.csv");
         editor.fill(editor.inputValue() + "\n75002\n");
         page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Dictionaries"))
               .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Preview the pull request")).click();

         assertThat(page.locator("#refusal")).hasText("empty line 14 in dictionary postal-codes-fr.csv");
         assertThat(page.locator("#context .editor .refused"))
               .hasText("empty line 14 in dictionary postal-codes-fr.csv");
         assertThat(page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview")))
               .hasCount(0);
         screenshot(page, "context-empty-line-refused");
      }
   }

   // E1.10 in a team dictionary: a test password is flagged where a refusal
   // used to show, beside the editor and on the preview, and the pull request
   // still opens in GitHub
   @Test
   void aTestPasswordInATeamDictionaryIsFlaggedAndThePullRequestStillOpens() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         dictionary(page, "test-logins.yaml")
               .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Edit test-logins.yaml")).click();
         Locator editor = page.getByLabel("Content of test-logins.yaml");
         editor.fill("user.password:\n  - <password>\n  - Test1234!\n");
         page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Dictionaries"))
               .getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Preview the pull request")).click();

         String flag = ".foundry/dictionaries/test-logins.yaml holds a value that looks like a credential (password). "
               + "The pull request can still be opened: check it is a test value.";
         assertThat(page.locator("#context .editor .flags li")).hasText(new String[]{flag});
         assertThat(page.locator("#context .editor .refused")).hasCount(0);
         Locator preview = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview"));
         assertThat(preview.locator("#change-flags li")).hasText(new String[]{flag});
         assertThat(preview.locator("#change-diff .added")).hasText(new String[]{"+   - Test1234!"});
         screenshot(page, "context-dictionary-flagged");

         preview.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Open PR on GitHub")).click();
         assertThat(preview.getByRole(AriaRole.LINK,
               new Locator.GetByRoleOptions().setName("https://github.com/payments/order-api/pull/45"))).isVisible();
         screenshot(page, "context-dictionary-flagged-pull-request");
      }
   }

   private Page contextScreen(BrowserContext browser) {
      Page page = browser.newPage();
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Context").setExact(true)).click();
      return page;
   }

   private static Locator dictionary(Page page, String name) {
      return page.locator("#dictionaries tbody tr").filter(
            new Locator.FilterOptions().setHas(page.locator("td.name", new Page.LocatorOptions().setHasText(name))));
   }
}
