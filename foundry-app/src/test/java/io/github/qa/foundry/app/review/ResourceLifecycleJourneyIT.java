package io.github.qa.foundry.app.review;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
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
import org.junit.jupiter.api.Test;

/**
 * The lifecycle of a resource in a browser (E3.5; PRD §19, Générer zone 6,
 * Revue des exemples zone 3, Vue d'ensemble zone 7, Workflows zones 2 and 3):
 * Claire generates with « State transitions », reads one example per state, the
 * transitions covered on those possible with the one left named, then builds
 * the workflow of the path from the contract alone.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "lifecycle-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ResourceLifecycleJourneyIT {
   private static final String CONTRACT = "reference/order-api-2.0-lifecycle/order-api-2.0.yaml";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Test
   void claireCoversEachStateAndSeesTheTransitionLeftToDescribe() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         page.navigate(index + "#generate");
         page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(CONTRACT));
         page.getByLabel("Nominal", new Page.GetByLabelOptions().setExact(true)).uncheck();
         page.getByLabel("Declared errors", new Page.GetByLabelOptions().setExact(true)).uncheck();
         page.getByLabel("State transitions", new Page.GetByLabelOptions().setExact(true)).check();
         screenshot(page, "lifecycle-generate");
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();

         Locator items = page.locator("#items > li");
         assertThat(items).hasCount(3);
         assertThat(items.nth(1)).containsText("state.transitions status PAID");
         assertThat(items.first()).containsText("State transitions");
         assertThat(items.first()).containsText("state.transitions v1");
         screenshot(page, "lifecycle-review");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Overview").setExact(true)).click();
         Locator transitions = page.locator("#state-transitions");
         assertThat(transitions.locator(".figure")).hasText("2 / 3 transitions");
         assertThat(transitions.locator(".missing")).hasText(new String[]{"Not covered: status PENDING → CANCELLED"});
         screenshot(page, "lifecycle-overview");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Workflows").setExact(true)).click();
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Build from Gherkin")).click();
         page.locator("#workflow-contract").setInputFiles(ReferenceDatasets.path(CONTRACT));
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Build the workflows")).click();
         Locator documents = page.locator("#workflow-documents tbody tr");
         assertThat(documents.locator(".built-from")).hasText(new String[]{"State transitions · status"});
         assertThat(documents.locator(".status")).hasText(new String[]{"✓ Valid"});
         screenshot(page, "lifecycle-workflows");
      }
   }
}
