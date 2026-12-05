package io.github.qa.foundry.app.review;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.screenshot;
import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.cli.FoundryCli;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.PrintStream;
import java.io.UncheckedIOException;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Story « Voir la couverture par opération et par technique » in a browser
 * (E5.2; PRD §19, Vue d'ensemble, zone 7): Claire opens the Overview of the web
 * component {@code <microcks-foundry>} before delivering. One test per
 * acceptance criterion; the figures are those {@code foundry generate} prints
 * for the same contract, seed and techniques.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class CoverageJourneyIT {
   private static final String PAYMENT_CONTRACT = "reference/payment-api-2.1/payment-api-2.1.yaml";
   private static final String SCENARIO_CONTRACT = "reference/gherkin-pastry/pastry-orders-1.0.yaml";
   private static final String SCENARIOS = "reference/gherkin-coverage/features/payments-coverage.feature";
   private static final Path PAYMENTS_TEAM = Path.of("src", "test", "resources", "team-spaces", "payments-team");
   private static final Map<String, String> TECHNIQUES = Map.of("equivalence-partitions", "Equivalence partitions",
         "boundary-values", "Boundary values", "nominal", "Nominal", "declared-error", "Declared errors");

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Par technique (FR-502): chaque technique affiche opérations
   // couvertes sur total, les chiffres du rapport de la CLI
   @Test
   void AC01_eachTechniqueShowsTheOperationsItCoversOnTheTotalAsTheCliReportsThem() throws IOException {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         page.navigate(index + "#generate");
         page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT));
         page.getByLabel("Boundary values").check();
         page.getByLabel("Equivalence partitions").check();
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();
         assertThat(page.locator("#items > li").first()).isVisible();

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Overview").setExact(true)).click();

         List<String> cli = cliReport(ReviewScreenJourneyIT.CONTRACT, "nominal", "declared-error", "boundary-values",
               "equivalence-partitions");
         List<String> operationLines = cli.stream().filter(line -> line.matches("^[A-Z]+ /\\S* : .*$")).toList();
         Locator byTechnique = page.getByRole(AriaRole.REGION,
               new Page.GetByRoleOptions().setName("Coverage by technique"));
         TECHNIQUES.forEach((code, name) -> {
            long covered = operationLines.stream()
                  .filter(line -> Arrays.asList(line.split(" : ")[1].split(", ")).contains(code)).count();
            assertThat(technique(byTechnique, name).locator(".figure"))
                  .hasText(covered + " / " + operationLines.size() + " ops");
         });
         assertTrue(operationLines.size() > 0, cli.toString());
         assertThat(page.locator("#coverage-summary")).hasText(
               cli.stream().filter(line -> line.contains("operations with a nominal")).findFirst().orElseThrow());
         screenshot(page, "overview");
      }
   }

   // AC-02 — Par opération (FR-502): la suppression d'un paiement sans exemple
   // d'erreur est signalée « sans cas d'erreur »
   @Test
   void AC02_anOperationWithoutErrorExampleIsFlaggedWithoutErrorCase() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         page.navigate(index + "#generate");
         page.getByLabel("Language").selectOption("fr");
         page.getByLabel("Contrat", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(PAYMENT_CONTRACT));
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Générer les exemples")).click();
         assertThat(page.locator("#items > li").first()).isVisible();

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Vue d'ensemble").setExact(true)).click();

         Locator deletion = page
               .getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Couverture par opération"))
               .locator("tbody tr").filter(new Locator.FilterOptions().setHasText("DELETE /payments/{paymentId}"));
         assertThat(deletion.locator(".flag")).hasText("Sans cas d'erreur");
         assertThat(deletion.locator(".technique")).hasText(new String[]{"Nominal"});
         screenshot(page, "overview-no-error-case");
      }
   }

   // AC-03 — Scénarios Gherkin (FR-502): 12 scénarios dont 9 reliés → 9 sur 12
   @Test
   void AC03_theGherkinCoverageShowsNineScenariosTracedOnTwelve() {
      String proposal = given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(SCENARIO_CONTRACT).toFile(), "application/yaml")
            .multiPart("features", "payments-coverage.feature", bytes(SCENARIOS), "text/plain")
            .multiPart("featurePaths", "features/payments-coverage.feature").when().post("/api/proposals/scenarios")
            .then().statusCode(201).extract().path("proposal.proposalId");
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         page.navigate(index + "?proposal=" + proposal);
         assertThat(page.locator("#items > li").first()).isVisible();

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Overview").setExact(true)).click();

         Locator gherkin = technique(
               page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Coverage by technique")),
               "Gherkin scenarios traced");
         assertThat(gherkin.locator(".figure")).hasText("9 / 12");
         screenshot(page, "overview-gherkin");
      }
   }

   private static Locator technique(Locator zone, String name) {
      return zone.locator("li").filter(new Locator.FilterOptions()
            .setHas(zone.page().locator(".technique-name", new Page.LocatorOptions().setHasText(name))));
   }

   /** What {@code foundry generate} prints for that contract and techniques. */
   private static List<String> cliReport(String contract, String... techniques) throws IOException {
      Path output = Files.createTempDirectory("coverage-cli");
      List<String> arguments = new ArrayList<>(
            List.of("generate", "--contract", ReferenceDatasets.path(contract).toString(), "--team-space",
                  PAYMENTS_TEAM.toString(), "--output-directory", output.toString(), "--language", "en"));
      Arrays.stream(techniques).forEach(technique -> arguments.addAll(List.of("--technique", technique)));
      ByteArrayOutputStream printed = new ByteArrayOutputStream();
      new FoundryCli().run(arguments.toArray(String[]::new), new PrintStream(printed, true, StandardCharsets.UTF_8),
            new PrintStream(new ByteArrayOutputStream()), Map.of());
      return printed.toString(StandardCharsets.UTF_8).lines().map(String::trim).toList();
   }

   private static byte[] bytes(String resource) {
      try {
         return Files.readAllBytes(ReferenceDatasets.path(resource));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
