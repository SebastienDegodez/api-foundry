package io.github.qa.foundry.app.examples;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.Test;

/**
 * Story #12 in a browser: the person picks the technique « Boundary values »
 * (zone 6 of the Generate mock-up), each example cites its algorithm and the
 * fields not covered are listed (zone 3 of the Review mock-up).
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class TechniquesJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Test
   void boundaryValuesCiteTheirAlgorithmAndTheUncoveredFieldsAreListed() {
      Page page = context.newPage();
      page.navigate(index + "#generate");
      page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
            .setInputFiles(ReferenceDatasets.path(ReferenceDatasets.SHOP_CONTRACT));
      page.getByLabel("Nominal").uncheck();
      page.getByLabel("Boundary values").check();
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();

      Locator boundary = ReviewScreen.row(page, "POST /orders", "boundary.values price 1000.00");
      assertThat(boundary).hasCount(1);
      assertThat(boundary.locator(".technique")).hasText("Boundary values");
      assertThat(boundary.locator(".algorithm")).hasText("boundary.values v1");
      assertThat(page.locator("#uncovered li").filter(new Locator.FilterOptions().setHasText("quantity"))).hasText(
            "POST /orders · quantity: not covered by Boundary values, boundary.values v1 (no constraint to vary)");
   }
}
