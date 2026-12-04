package io.github.qa.foundry.app.aiproviders;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * The administration of the AI providers in a browser (E4.5, §11 Audit; PRD
 * §19, Administration : fournisseurs IA, zones 1 to 4, and Contexte, zone 6):
 * Copilot CLI enabled for every team space (a scripted executable, no network),
 * the OpenAI-compatible endpoint simulated by Microcks for {@code openai-team}
 * only ({@link OpenAiSimulation}). A member of {@code openai-team} generates
 * with it; Nadia, of the group {@code foundry-admins}, reads the providers, the
 * data rules and the usage. The screenshots land in {@code target/screenshots}.
 */
@QuarkusTest
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
@QuarkusTestResource(value = OpenAiSimulation.class, restrictToAnnotatedClass = true)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class AiProviderAdministrationJourneyIT {
   private static final String PASTRY = "reference/api-pastry-2.0-ai/api-pastry-2.0.yaml";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-02 — zone 6 of the Context screen: a space the endpoint serves sees it
   // and uses it, then generates with it
   @Test
   @Order(1)
   @TestSecurity(user = "omar", roles = "openai-team")
   void AC02_theSpaceTheEndpointServesSeesItAndGeneratesWithIt() {
      try (BrowserContext omars = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(omars);
         Locator rows = engines(page);
         assertThat(rows).hasCount(3);
         assertThat(rows.nth(0)).containsText("GitHub Copilot CLI");
         assertThat(rows.nth(1)).containsText("OpenAI-compatible endpoint");
         assertThat(rows.nth(1)).containsText("gpt-4o-mini");
         assertThat(rows.nth(1).getByRole(AriaRole.RADIO)).isChecked();
         assertThat(rows.nth(2)).containsText("No AI");
         screenshot(page, "context-ai-engines-openai-team");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate").setExact(true)).click();
         page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(PASTRY));
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();
         assertThat(page.locator("#items > li.ai")).hasCount(1);
      }
   }

   // AC-02 — a space the endpoint does not serve does not see it
   @Test
   @Order(2)
   @TestSecurity(user = "claire", roles = "claims-team")
   void AC02_aSpaceTheEndpointDoesNotServeDoesNotSeeIt() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         Locator rows = engines(page);
         assertThat(rows).hasCount(2);
         assertThat(rows.nth(0)).containsText("GitHub Copilot CLI");
         assertThat(rows.nth(1)).containsText("No AI");
         assertThat(page.getByRole(AriaRole.LINK, new Page.GetByRoleOptions().setName("Administration"))).isVisible();
         screenshot(page, "context-ai-engines-claims-team");
      }
   }

   // AC-01, AC-03 — zones 1 to 4 of the Administration screen
   @Test
   @Order(3)
   @TestSecurity(user = "nadia", roles = "foundry-admins")
   void AC01_AC03_nadiaReadsTheProvidersTheDataRulesAndTheUsage() {
      try (BrowserContext nadias = ReviewScreen.browser(context.browser())) {
         Page page = nadias.newPage();
         page.navigate(index.toString() + "#admin");
         Locator header = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("AI providers"));
         assertThat(header).containsText("Configured by the instance administrator only");

         Locator providers = page.locator("#ai-providers tbody tr");
         assertThat(providers.filter(new Locator.FilterOptions().setHasText("GitHub Copilot CLI")))
               .containsText("All spaces");
         Locator openAi = providers.filter(new Locator.FilterOptions().setHasText("OpenAI-compatible endpoint"));
         assertThat(openAi).containsText(OpenAiSimulation.SPACE);
         assertThat(openAi).containsText("gpt-4o-mini");

         Locator rules = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Data rules"));
         assertThat(rules.getByRole(AriaRole.CHECKBOX).nth(0)).isChecked();
         assertThat(rules.getByRole(AriaRole.CHECKBOX).nth(1)).isChecked();

         Locator usage = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Usage"));
         assertThat(usage.locator("#ai-usage tbody tr")
               .filter(new Locator.FilterOptions().setHasText("OpenAI-compatible endpoint"))).isVisible();
         Locator call = usage.locator("#ai-calls tbody tr")
               .filter(new Locator.FilterOptions().setHasText(OpenAiSimulation.SPACE)).first();
         assertThat(call).containsText("gap-filling");
         assertThat(call).containsText("gpt-4o-mini");
         assertThat(call).containsText("1.00");
         assertThat(call).containsText("POST /pastry request.body.price (price)");
         screenshot(page, "admin-ai-providers");
      }
   }

   private Page contextScreen(BrowserContext browser) {
      Page page = browser.newPage();
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Context").setExact(true)).click();
      return page;
   }

   private static Locator engines(Page page) {
      return page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("AI, optional"))
            .locator("#ai-engines tbody tr");
   }
}
