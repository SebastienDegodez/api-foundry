package io.github.qa.foundry.app.teammemory;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.restassured.RestAssured.given;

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
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import java.io.IOException;
import java.net.URISyntaxException;
import java.net.URL;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Map;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * The memory of a team in a browser (E4.2, PRD H1; PRD §19, Contexte, zone 4 «
 * Mémoire »): after three corrections of {@code customer.id} to
 * {@code CUS-20931}, Claire sees the value proposed on the Context screen of
 * the web component {@code <microcks-foundry>}, promotes it by a pull request
 * opened in GitHub simulated by Microcks, or discards it for good. The
 * screenshots land in {@code target/screenshots}. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-qa-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class TeamMemoryJourneyIT {
   private static final String PATH = "request.body.customer.id";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @ConfigProperty(name = "foundry.decisions.directory")
   String decisions;

   @BeforeEach
   void forgetWhatWasLearned() throws IOException {
      Files.deleteIfExists(Path.of(decisions, "payments-qa-team", "memory.jsonl"));
      Files.deleteIfExists(Path.of(decisions, "payments-qa-team", "memory-discards.jsonl"));
   }

   // AC-01, AC-02 — the value corrected three times is proposed, seen 3×, and
   // promoted by a pull request adding one line to customers.yaml
   @Test
   void claireSeesTheValueProposedAndPromotesItByAPullRequest() {
      correctThreeTimes("CUS-20931");
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         Locator memory = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Memory"));
         assertThat(memory.locator(".hybrid")).hasText("Hybrid: learned here, promoted by PR");
         assertThat(memory.locator("#memory-values .field")).hasText(new String[]{"customer.id"});
         assertThat(memory.locator("#memory-values .learned")).hasText(new String[]{"CUS-20931"});
         assertThat(memory.locator("#memory-values .seen")).hasText(new String[]{"3×"});
         assertThat(memory.locator(".promoted")).hasText("Promoted: customers.yaml (customer.id)");
         screenshot(page, "context-memory");

         memory.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Promote CUS-20931 of customer.id"))
               .click();
         Locator preview = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Pull request preview"));
         assertThat(preview.locator(".file code")).hasText(".foundry/memory/customers.yaml");
         assertThat(preview.locator("#change-diff .added")).hasText(new String[]{"+   - CUS-20931"});
         assertThat(preview.locator("#change-diff .removed")).hasCount(0);
         screenshot(page, "context-memory-preview");
         preview.getByLabel("Target repository").selectOption("github:payments/order-api");
         preview.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Open PR on GitHub")).click();

         assertThat(preview.getByRole(AriaRole.LINK,
               new Locator.GetByRoleOptions().setName("https://github.com/payments/order-api/pull/44"))).isVisible();
         screenshot(page, "context-memory-pull-request");
      }
   }

   // AC-03 — a discarded value leaves the memory and is not proposed again
   @Test
   void claireDiscardsAValueForGood() {
      correctThreeTimes("CUS-00000");
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = contextScreen(claires);
         Locator memory = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Memory"));
         memory.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Discard CUS-00000 of customer.id"))
               .click();

         assertThat(memory.getByRole(AriaRole.STATUS))
               .hasText("Discarded: CUS-00000 of customer.id will not be proposed again.");
         assertThat(memory.locator("#memory-values")).hasCount(0);
         screenshot(page, "context-memory-discarded");
      }
   }

   private Page contextScreen(BrowserContext browser) {
      Page page = browser.newPage();
      page.navigate(index.toString());
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Context").setExact(true)).click();
      return page;
   }

   private static void correctThreeTimes(String value) {
      for (int time = 0; time < 3; time++) {
         JsonPath review = given().accept(ContentType.JSON)
               .multiPart("contract", contract().toFile(), "application/yaml").when().post("/api/proposals").then()
               .statusCode(201).extract().jsonPath();
         String item = review.getString("items.find { it.operation == 'POST /customers' && it.values.find { it.path"
               + " == '" + PATH + "' } != null }.itemName");
         given().accept(ContentType.JSON).contentType(ContentType.JSON)
               .body(Map.of("operation", "POST /customers", "itemName", item, "path", PATH, "value", value)).when()
               .post("/api/proposals/{id}/items/correct", review.getString("proposalId")).then().statusCode(200);
      }
   }

   private static Path contract() {
      try {
         return Path.of(TeamMemoryJourneyIT.class.getClassLoader().getResource("memory/customer-api.yaml").toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(e);
      }
   }
}
