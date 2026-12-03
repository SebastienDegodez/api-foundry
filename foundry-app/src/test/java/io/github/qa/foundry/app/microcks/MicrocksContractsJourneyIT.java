package io.github.qa.foundry.app.microcks;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import com.microsoft.playwright.options.SelectOption;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.net.URL;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

/**
 * Story #29 in a browser (zone 2 of the Sources mock-up): Karim picks Order API
 * 1.3 in the list of the APIs imported in Microcks, reads its six operations
 * and generates its examples. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = MicrocksHolder.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class MicrocksContractsJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @BeforeAll
   static void importTheContracts() {
      ImportedContracts.microcks();
   }

   @Test
   void karimPicksAnApiImportedInMicrocksAndGeneratesFromIt() {
      Page page = context.newPage();
      page.navigate(index.toString());
      page.getByLabel("API imported in Microcks")
            .selectOption(new SelectOption().setLabel("Order API 1.3 · common API"));

      assertThat(page.locator("#overview")).hasText("Order API 1.3: 6 operations");
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();
      assertThat(ReviewScreen.row(page, "POST /orders/{id}/cancel", "nominal")).hasCount(1);
   }
}
