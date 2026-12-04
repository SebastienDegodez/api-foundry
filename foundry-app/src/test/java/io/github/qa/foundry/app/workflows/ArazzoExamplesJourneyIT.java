package io.github.qa.foundry.app.workflows;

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
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URISyntaxException;
import java.net.URL;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;

/**
 * Story « Compléter les exemples d'un Arazzo existant » in a browser (E3.8; PRD
 * §19, Workflows, zones 1 to 3): Claire picks Order API 1.3 and her existing «
 * Place and pay an order », sees the workflow of the document (zone 2), each
 * step with its example, reused or new, and the identifier it takes from the
 * earlier steps (zone 3), then reviews the new examples. The cancellation
 * workflow shows its step on {@code cancelOrder} flagged. The screenshots land
 * in {@code target/screenshots}.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "journeys-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ArazzoExamplesJourneyIT {
   private static final String DATASET = "reference/arazzo-examples/";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01, AC-03 on the Workflows screen: complete, read each step, review
   @Test
   void claireCompletesTheExamplesOfPlaceAndPayAnOrderThenReviewsTheNewOnes() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = complete(claire, "en", "place-and-pay-an-order.arazzo.yaml", "Complete an Arazzo",
               "Complete the examples");

         Locator documents = page.locator("#workflow-documents tbody tr");
         assertThat(documents.locator(".name")).hasText("place-and-pay-an-order");
         assertThat(documents.locator(".built-from")).hasText("Arazzo · place-and-pay-an-order.arazzo.yaml");
         assertThat(documents.locator(".status")).hasText("✓ 2 new · 2 reused");
         Locator steps = page.locator("#workflow-detail .step");
         assertThat(steps.locator(".operation")).hasText(new String[]{"POST /orders", "POST /orders/{orderId}/payments",
               "GET /orders/{orderId}", "GET /payments/{paymentId}"});
         assertThat(steps.locator(".reuse")).hasText(new String[]{"Reused", "Reused", "New", "New"});
         assertThat(steps.nth(2).locator(".value")).hasText("orderId = ORD-104233 from createOrder");
         assertThat(steps.nth(3).locator(".value")).hasText("paymentId = PAY-5531 from payOrder");
         screenshot(page, "workflows-arazzo-examples");

         page.locator("#review-arazzo-examples").click();
         assertThat(page.locator("#items > li")).hasCount(2);
      }
   }

   // AC-02: the step on cancelOrder, absent from Order API 1.3, flagged; in French
   @Test
   void theStepOnCancelOrderIsFlaggedInFrench() {
      try (BrowserContext claire = ReviewScreen.browser(context.browser())) {
         Page page = complete(claire, "fr", "cancel-an-order.arazzo.yaml", "Compléter un Arazzo",
               "Compléter les exemples");

         assertThat(page.locator("#workflow-documents tbody tr .status")).hasText("! 1 signalées");
         assertThat(page.locator("#workflow-detail .flag")).containsText("cancelOrder");
         screenshot(page, "workflows-arazzo-cancel-fr");
      }
   }

   private Page complete(BrowserContext browser, String language, String arazzo, String open, String run) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Workflows").setExact(true)).click();
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName(open)).click();
      page.locator("#arazzo-contract").setInputFiles(resource(DATASET + "order-api-1.3.yaml"));
      page.locator("#arazzo-document").setInputFiles(resource(DATASET + arazzo));
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName(run)).click();
      return page;
   }

   private static Path resource(String name) {
      try {
         return Path.of(ArazzoExamplesJourneyIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
