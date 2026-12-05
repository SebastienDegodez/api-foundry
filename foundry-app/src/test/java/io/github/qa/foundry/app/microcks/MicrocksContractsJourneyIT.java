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
      page.navigate(index + "#generate");
      page.getByLabel("API imported in Microcks")
            .selectOption(new SelectOption().setLabel("Order API 1.3 · common API"));

      assertThat(page.locator("#overview")).hasText("Order API 1.3: 6 operations");
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();
      assertThat(ReviewScreen.row(page, "POST /orders/{id}/cancel", "nominal")).hasCount(1);
   }

   // §19 « Foundry autonome », zone 1: from the Overview, the search of the top
   // bar finds an API of Microcks and opens Generate with it chosen
   @Test
   void karimFindsAnApiFromTheSearchAndGeneratesFromIt() {
      Page page = context.newPage();
      page.navigate(index.toString());
      page.getByRole(AriaRole.COMBOBOX, new Page.GetByRoleOptions().setName("Search")).fill("order 1.3");
      page.getByRole(AriaRole.OPTION, new Page.GetByRoleOptions().setName("Order API 1.3")).click();

      assertThat(page.locator("#overview")).hasText("Order API 1.3: 6 operations");
      assertThat(page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate").setExact(true)))
            .hasAttribute("aria-current", "page");
   }
}
