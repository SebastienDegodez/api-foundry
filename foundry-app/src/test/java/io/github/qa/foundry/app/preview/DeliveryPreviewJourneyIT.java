package io.github.qa.foundry.app.preview;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;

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
 * The preview in a browser (E1.10): after generating the API Pastry 2.0
 * examples, Claire opens « Preview » and sees the examples file with its added
 * lines, its diff, why each change was made, the five checks passed and the
 * pull request description, which she rewrites before approving.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class DeliveryPreviewJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // Walking skeleton of S1_Claire voit les fichiers, le diff, la raison et
   // l'algorithme de chaque changement
   @Test
   void clairePreviewsTheDeliveryAndRewritesItsDescription() {
      // A browser of her own: the language another journey chose stays in its
      // browser's storage.
      try (BrowserContext clairesBrowser = context.browser().newContext()) {
         previewAndRewrite(clairesBrowser.newPage());
      }
   }

   private void previewAndRewrite(Page page) {
      page.navigate(index.toString());
      page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
            .setInputFiles(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT));
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();

      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Preview")).click();

      Locator preview = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Preview before delivery"));
      assertThat(preview.getByText("examples/api-pastry-2.0.examples.yaml").first()).isVisible();
      assertThat(preview.getByText("+53 −0")).isVisible();
      assertThat(preview.locator("#preview-diff .added")).hasCount(53);
      assertThat(preview.locator("#preview-changes li")).hasCount(4);
      Locator checks = preview.locator("#preview-checks tbody tr");
      assertThat(checks).hasCount(5);
      assertThat(checks.filter(new Locator.FilterOptions().setHasText("Passed"))).hasCount(5);

      preview.getByLabel("Title").fill("foundry: examples for API Pastry 2.0");
      preview.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Save the description")).click();
      assertThat(preview.getByLabel("Title")).hasValue("foundry: examples for API Pastry 2.0");
      assertThat(page.locator("#refusal")).isEmpty();
   }
}
