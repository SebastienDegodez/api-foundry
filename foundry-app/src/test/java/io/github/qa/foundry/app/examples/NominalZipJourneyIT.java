package io.github.qa.foundry.app.examples;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Download;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.Response;
import com.microsoft.playwright.options.AriaRole;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.io.IOException;
import java.net.URL;
import java.nio.file.Files;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * AC-05 (NFR-009): the journey load, generate, approve, download passes in a
 * browser on the versioned API Pastry 2.0 reference dataset, and a gap with the
 * expected file shows the diff. The web page DELIVER adds under
 * {@code META-INF/resources} carries, in English: a file input labelled «
 * Contract », a button « Generate examples », one button « Accept » per pending
 * example (gone once accepted), a button « Approve » and a link « Download ZIP
 * » shown only once the proposal is approved.
 *
 * <p>
 * The browser is Playwright's own unless {@link ConfigurableBrowserAdapter}
 * names an installed one.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class NominalZipJourneyIT {
   private static final String EXAMPLES_FILE = "examples/api-pastry-2.0.examples.yaml";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // S5_Le parcours charger, générer, approuver, télécharger passe dans un
   // navigateur
   @Test
   void S5_loadGenerateApproveDownloadPassesInABrowser() throws IOException {
      Page page = context.newPage();
      Response response = page.navigate(index + "#generate");
      assertEquals(200, response.status(), "the web page is served at " + index);
      assertThat(page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))).isVisible();

      page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
            .setInputFiles(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT));
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();
      Locator accept = page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Accept"));
      // Three nominal examples and, since story #10, the declared 404 of reading a
      // pastry.
      assertThat(accept).hasCount(4);
      for (int remaining = 3; remaining >= 0; remaining--) {
         accept.first().click();
         assertThat(accept).hasCount(remaining);
      }
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Approve")).click();
      Download download = page.waitForDownload(
            () -> page.getByRole(AriaRole.LINK, new Page.GetByRoleOptions().setName("Download ZIP")).click());

      assertEquals("api-pastry-2.0-examples.zip", download.suggestedFilename());
      Map<String, String> entries = ExamplesFiles.zipEntries(Files.readAllBytes(download.path()));
      assertEquals(List.of(EXAMPLES_FILE), List.copyOf(entries.keySet()));
      String diff = ExamplesFiles.diff(ReferenceDatasets.text(ReferenceDatasets.PASTRY_EXPECTED_EXAMPLES),
            entries.get(EXAMPLES_FILE));
      assertTrue(diff.isEmpty(), "the downloaded examples file differs from the expected one:\n" + diff);
   }
}
