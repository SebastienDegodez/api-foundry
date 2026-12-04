package io.github.qa.foundry.app.traffic;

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
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.net.URL;
import java.util.regex.Pattern;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * Story « Donner une suite graduée à un écart » in a browser (E2.6, E2.10,
 * E2.13; PRD §19, Divergence detail zone 5 « Who is right? » and Settings zone
 * 2 « Divergence handling »): once follow-up-team's Collector exported the 40
 * creations of an order ({@link FieldDivergencesSources}), Inès reads the
 * follow-up of each divergence, judges the contract outdated on {@code status}
 * and previews the pull request that adds SHIPPED, judges the implementation
 * suspect on {@code customer.email} and is offered Microcks' test launcher, and
 * reads how her team follows its divergences. The screenshots land in
 * {@code target/screenshots}. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = FieldDivergencesSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "follow-up-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class DivergenceFollowUpJourneyIT {
   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Inject
   OtlpReceiver receiver;

   @ConfigProperty(name = "foundry.decisions.directory")
   Path decisions;

   @BeforeEach
   void theCollectorExportedTheCreations() throws IOException {
      Files.deleteIfExists(decisions.resolve("follow-up-team").resolve("divergence-decisions.jsonl"));
      FieldDivergencesSources.exported(receiver.port(), DivergenceFollowUpApiIT.TOKEN);
   }

   // AC-04 on the list, AC-01 on zone 5: the contract is outdated on status,
   // the preview adds SHIPPED
   @Test
   void AC01_AC04_inesJudgesTheContractOutdatedAndPreviewsThePullRequest() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = detail(ines, "en");

         Locator differences = page.locator("#field-differences tbody tr");
         assertThat(differences.locator(".follow-up"))
               .hasText(new String[]{"Alert · decision required", "Ignored", "Alert · decision required"});
         Locator zone = page.locator("#who-is-right");
         assertThat(zone.locator("h3")).hasText("Who is right?");
         assertThat(zone).containsText("Foundry does not judge the implementation: Microcks tests it.");
         zone.locator("#follow-up-divergence").selectOption("201 · status");
         zone.getByRole(AriaRole.RADIO, new Locator.GetByRoleOptions().setName("The contract is outdated")).check();
         screenshot(page, "divergence-follow-up-who-is-right");

         zone.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Create PR on git")).click();
         assertThat(page.locator("#correction-heading")).hasText("Review the changes before the pull request");
         assertThat(page.locator("#correction-diff .added").first()).containsText("- SHIPPED");
         assertThat(page.locator("#correction-not-deliverable")).containsText("This contract was read in Microcks");
         screenshot(page, "divergence-follow-up-preview");
      }
   }

   // AC-03 on zone 5: the implementation looks wrong on customer.email, Foundry
   // offers Microcks' test launcher and the contract stays as it is
   @Test
   void AC03_inesJudgesTheImplementationSuspectAndIsOfferedTheMicrocksTest() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = detail(ines, "en");
         Locator zone = page.locator("#who-is-right");
         zone.locator("#follow-up-divergence").selectOption("request · customer.email");
         zone.getByRole(AriaRole.RADIO, new Locator.GetByRoleOptions().setName("The implementation looks wrong"))
               .check();
         zone.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Propose the Microcks test")).click();

         Locator test = page.locator("#microcks-test");
         assertThat(test).containsText("The contract stays as it is");
         assertThat(test.getByRole(AriaRole.LINK,
               new Locator.GetByRoleOptions().setName("Run the Microcks test of POST /orders")))
               .hasAttribute("href", Pattern.compile("/tests/create\\?service=[0-9a-f]+$"));
         assertThat(zone.locator(".decided")).containsText("Implementation looks wrong · ines");
         screenshot(page, "divergence-follow-up-microcks-test");
      }
   }

   // Settings zone 2: the team's mode and rules, read-only, from config.yaml
   @Test
   void inesReadsHowHerTeamFollowsItsDivergences() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = ines.newPage();
         page.addInitScript("localStorage.setItem('foundry.language', 'en')");
         page.navigate(index.toString());
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Settings")).click();

         Locator handling = page.locator("#divergence-handling");
         assertThat(handling.locator("h3")).hasText("Divergence handling");
         assertThat(handling.getByRole(AriaRole.RADIO, new Locator.GetByRoleOptions().setName("Alert, PR on demand")))
               .isChecked();
         assertThat(handling.getByRole(AriaRole.RADIO, new Locator.GetByRoleOptions().setName("PR only"))).isDisabled();
         assertThat(handling.locator("#divergence-rules")).containsText("header-not-declared");
         assertThat(handling).containsText(".foundry/config.yaml");
         screenshot(page, "divergence-follow-up-settings");
      }
   }

   // E1.21: zone 5 in French
   @Test
   void whoIsRightSpeaksFrench() {
      try (BrowserContext ines = ReviewScreen.browser(context.browser())) {
         Page page = detail(ines, "fr");
         Locator zone = page.locator("#who-is-right");
         assertThat(zone.locator("h3")).hasText("Qui a raison ?");
         assertThat(zone.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Ignorer cette règle")))
               .isVisible();
         screenshot(page, "divergence-follow-up-who-is-right-fr");
      }
   }

   private Page detail(BrowserContext browser, String language) {
      Page page = browser.newPage();
      page.addInitScript("localStorage.setItem('foundry.language', '" + language + "')");
      page.navigate(index.toString());
      boolean english = "en".equals(language);
      page.getByRole(AriaRole.BUTTON,
            new Page.GetByRoleOptions().setName(english ? "Contract vs traffic" : "Contrat vs trafic")).click();
      page.getByRole(AriaRole.BUTTON,
            new Page.GetByRoleOptions()
                  .setName(english ? "Review POST /orders of Order API 1.3" : "Examiner POST /orders de Order API 1.3")
                  .setExact(true))
            .first().click();
      return page;
   }
}
