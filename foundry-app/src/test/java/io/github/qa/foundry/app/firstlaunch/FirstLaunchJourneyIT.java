package io.github.qa.foundry.app.firstlaunch;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.junit.TestProfile;
import java.net.URL;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * Story « Démarrer Foundry autonome par un premier lancement » in a browser
 * (E5.6, FR-506, NFR-001; PRD §19, Premier lancement zones 1 to 8, Foundry
 * autonome zones 1 to 3): Nadia signs in with OIDC on a real Keycloak, meets
 * the first launch of payments-team, and finishes it. One test per acceptance
 * criterion; GitHub is simulated by Microcks.
 */
@QuarkusTest
@TestProfile(StandaloneProfile.class)
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class FirstLaunchJourneyIT {
   private static final String CONTRACT = "reference/api-pastry-2.0/api-pastry-2.0.yaml";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @BeforeEach
   void noTeamFolder() {
      TeamSpacesDirectory.empty();
   }

   // AC-01 — Étapes obligatoires (FR-506, NFR-001): espace payments-team,
   // contrats dans payments/order-api, 3 contrats trouvés, connexion OIDC
   @Test
   void AC01_nadiaSignsInWithOidcFillsSpaceContractsAndDeliveryAndTheSpaceIsOperational() {
      try (BrowserContext nadias = ReviewScreen.browser(context.browser())) {
         Page page = signIn(nadias);
         Locator setup = setUpRegion(page);
         assertThat(setup).isVisible();
         assertThat(setup.getByLabel("Name")).hasValue("payments-team");
         setup.getByLabel("Git repository").fill("payments/order-api");
         setup.getByLabel("Contract files").fill("**/openapi.{yaml,json}");
         setup.getByLabel("Contract files").blur();
         assertThat(setup.locator("#contracts-found")).hasText("3 contracts found");
         setup.getByLabel("Pull requests on GitHub").check();
         assertThat(setup.getByRole(AriaRole.LINK, new Locator.GetByRoleOptions().setName("Install GitHub App")))
               .isVisible();
         setup.getByLabel("Microcks URL").fill("https://microcks.preprod.local");
         setup.getByLabel("Service account").fill("foundry-reader");
         setup.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Connect").setExact(true)).click();
         ReviewScreen.screenshot(page, "onboarding");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Finish setup")).click();

         assertThat(setUpRegion(page)).hasCount(0);
         assertThat(page.locator("#without-microcks")).hasCount(0);
         assertThat(page.locator("#team-space")).containsText("payments-team");
         // Set up, the space opens on its Overview (§19 « Foundry autonome »)
         assertThat(page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Overview").setExact(true)))
               .hasAttribute("aria-current", "page");
         assertThat(page.locator("#connection-repository")).hasText("✓ GitHub · payments/order-api");
         page.reload();
         assertThat(setUpRegion(page)).hasCount(0);
      }
   }

   // AC-02 — Microcks ignoré (FR-506): bandeau « Working without Microcks »,
   // correspondance flux → contrat par .foundry/mappings.yaml
   @Test
   void AC02_nadiaSkipsMicrocksAndABannerSaysFoundryWorksWithoutMicrocks() {
      try (BrowserContext nadias = ReviewScreen.browser(context.browser())) {
         Page page = signIn(nadias);
         Locator setup = setUpRegion(page);
         setup.getByLabel("Git repository").fill("payments/order-api");
         setup.getByLabel("Contract files").fill("**/openapi.{yaml,json}");
         setup.getByLabel("Pull requests on GitHub").check();
         setup.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Skip").setExact(true)).first()
               .click();
         assertThat(setup.locator("#microcks-skipped"))
               .hasText("Skipped: contracts come from git only, examples go out as PR or ZIP.");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Finish setup")).click();

         Locator banner = page.locator("#without-microcks");
         assertThat(banner).containsText("Working without Microcks.");
         assertThat(banner).containsText(
               "Contracts come from git. Examples are delivered as PR or ZIP, ready to import in any Microcks.");
         assertThat(banner.getByRole(AriaRole.LINK, new Locator.GetByRoleOptions().setName("Connect Microcks")))
               .isVisible();
         assertThat(page.locator("#connection-microcks")).hasText("Microcks · not connected Connect");
         assertTrue(TeamSpacesDirectory.read("payments-team", "mappings.yaml").contains("traffic:"),
               "flows reach their contract through .foundry/mappings.yaml");
         ReviewScreen.screenshot(page, "standalone");
      }
   }

   // AC-03 — ZIP seulement, sans IA (FR-506): aucune application GitHub à
   // installer ; étape IA laissée sur « aucune » ; la génération fonctionne
   @Test
   void AC03_nadiaChoosesZipOnlyWithoutAiAndNoGitHubAppIsAskedAndGenerationWorks() {
      try (BrowserContext nadias = ReviewScreen.browser(context.browser())) {
         Page page = signIn(nadias);
         Locator setup = setUpRegion(page);
         setup.getByLabel("Git repository").fill("payments/order-api");
         setup.getByLabel("Contract files").fill("**/openapi.{yaml,json}");
         setup.getByLabel("ZIP only").check();
         assertThat(setup.getByRole(AriaRole.LINK, new Locator.GetByRoleOptions().setName("Install GitHub App")))
               .hasCount(0);
         assertThat(setup.locator("#ai-choice")).containsText("No AI");

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Finish setup")).click();

         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate").setExact(true)).click();
         page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(CONTRACT));
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();
         assertThat(page.locator("#items > li").first()).isVisible();
      }
   }

   private Page signIn(BrowserContext browser) {
      Page page = browser.newPage();
      page.navigate(index.toString());
      page.locator("#username").fill(KeycloakSignIn.USER);
      page.locator("#password").fill(KeycloakSignIn.PASSWORD);
      page.locator("#kc-login").click();
      return page;
   }

   private static Locator setUpRegion(Page page) {
      return page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Set up a space"));
   }
}
