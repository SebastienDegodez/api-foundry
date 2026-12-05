package io.github.qa.foundry.app.integration;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Download;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.Request;
import com.microsoft.playwright.assertions.LocatorAssertions;
import com.microsoft.playwright.options.AriaRole;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.junit.TestProfile;
import java.net.URL;
import java.util.List;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.regex.Pattern;
import org.junit.jupiter.api.Test;

/**
 * Story « Utiliser Foundry intégré à Microcks » in a browser (E5.6 = FR-506,
 * §11 Langues = NFR-008; PRD §19, Vue d'ensemble intégrée à Microcks): Claire
 * signs in to a real Microcks protected by a real Keycloak, opens Foundry from
 * Microcks' navigation and works in it with Microcks' session, Microcks' theme
 * and Microcks' language. One test per acceptance criterion.
 */
@QuarkusTest
@TestProfile(InMicrocks.class)
@WithPlaywright(playwrightAdapter = HostBrowserAdapter.class)
class MicrocksModuleJourneyIT {
   // Inside Microcks, Foundry leaves the page to Microcks and draws only its
   // surfaces: the team space chip shows the theme.
   private static final String NO_BACKGROUND = "rgba(0, 0, 0, 0)";
   private static final String PAPER_SURFACE = "rgb(255, 255, 255)";
   private static final String DEEP_INK_SURFACE = "rgb(46, 59, 77)";
   private static final String DEEP_INK_TEXT = "rgb(232, 237, 244)";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // AC-01 — Accès depuis Microcks (FR-506): Claire connectée à Microcks ouvre
   // Foundry depuis la navigation; le module s'affiche dans Microcks, sans
   // connexion supplémentaire
   @Test
   void AC01_claireOpensFoundryFromMicrocksNavigationWithoutSigningInAgain() {
      try (BrowserContext claires = MicrocksPage.browser(context.browser())) {
         Page page = claires.newPage();
         MicrocksPage microcks = MicrocksPage.signedIn(page);
         List<Request> afterSignIn = new CopyOnWriteArrayList<>();
         page.onRequest(afterSignIn::add);

         Locator foundry = microcks.openFoundry(foundry());

         assertThat(
               foundry.getByRole(AriaRole.HEADING, new Locator.GetByRoleOptions().setName("Waiting for your decision")))
               .isVisible();
         assertThat(foundry.locator("#space")).hasText("payments-team");
         assertThat(page.locator(".nav-pf-vertical")).isVisible();
         assertThat(page.locator(".nav-pf-vertical .list-group-item.active")).hasText("Foundry");
         assertThat(foundry.locator("#decision-log")).isVisible();
         assertTrue(afterSignIn.stream().noneMatch(request -> request.url().contains("/protocol/openid-connect/auth")),
               "no sign-in page after Microcks' own");
         List<Request> foundryCalls = afterSignIn.stream()
               .filter(request -> request.url().startsWith(foundry() + "/api/")).toList();
         assertFalse(foundryCalls.isEmpty(), "Foundry was called");
         assertTrue(
               foundryCalls.stream()
                     .allMatch(request -> request.headers().getOrDefault("authorization", "").startsWith("Bearer ")),
               "every call carries Microcks' session as a bearer token");

         assertThat(foundry.locator("#contracts-count")).hasText("1");

         MicrocksPage.reviewOneExample(foundry);
         assertThat(foundry.locator("#decision-log")).containsText("claire accepted nominal");
         String pending = foundry.locator("#pending-count").textContent();
         for (int reads = 0; reads < 20; reads++) {
            page.waitForTimeout(300);
            String again = foundry.locator("#pending-count").textContent();
            if (again.equals(pending)) {
               break;
            }
            pending = again;
         }
         assertNotEquals("0", pending, "the examples left to review");
         assertTrue(
               List.copyOf(afterSignIn).stream()
                     .noneMatch(request -> request.url().contains("/protocol/openid-connect/auth")),
               "generating and deciding in Microcks ask no sign-in");
         page.reload();
         page.locator(".nav-pf-vertical .list-group-item").first().waitFor();
         foundry = microcks.openFoundry(foundry());
         assertThat(foundry.locator("#pending-count")).hasText(pending);
         assertThat(foundry.locator("nav .tab .count")).hasText(pending);
         assertThat(foundry.getByRole(AriaRole.REGION, new Locator.GetByRoleOptions().setName("Coverage by technique")))
               .containsText("of the team space are waiting for a decision");

         Download zip = MicrocksPage.approveAndDownload(foundry);
         assertEquals("api-pastry-2.0-examples.zip", zip.suggestedFilename());
         assertEquals(Pattern.compile("^blob:").matcher(zip.url()).find(), true, "saved from the fetched file");
         assertTrue(
               afterSignIn.stream().filter(request -> request.url().endsWith("/archive"))
                     .allMatch(request -> request.headers().getOrDefault("authorization", "").startsWith("Bearer ")),
               "the archive is fetched with Microcks' session");
         assertEquals(page.url().startsWith(MicrocksHost.microcks()), true, "Claire is still in Microcks");
         assertTrue(
               afterSignIn.stream()
                     .noneMatch(request -> request.isNavigationRequest() && request.url().startsWith(foundry())),
               "no page of Foundry opens instead of Microcks");
         assertTrue(
               afterSignIn.stream()
                     .noneMatch(request -> "POST".equals(request.method())
                           && request.url().contains("/login-actions/authenticate")),
               "Microcks' reload and the download ask Claire for no credentials");
         foundry.getByRole(AriaRole.BUTTON, new Locator.GetByRoleOptions().setName("Overview").setExact(true)).click();
         assertThat(foundry.locator("#deliveries-title ~ ul:not(#delivered-pull-requests)"))
               .containsText("api-pastry-2.0-examples.zip");
         microcks.screenshot("foundry-module-paper");
      }
   }

   // AC-02 — Thème suivi (FR-506): Microcks en thème Paper, Claire passe en Deep
   // Ink → Foundry passe en Deep Ink en moins de 1 seconde, sans rechargement
   @Test
   void AC02_foundryFollowsMicrocksFromPaperToDeepInkWithoutReload() {
      try (BrowserContext claires = MicrocksPage.browser(context.browser())) {
         Page page = claires.newPage();
         MicrocksPage microcks = MicrocksPage.signedIn(page);
         Locator foundry = microcks.openFoundry(foundry());
         assertThat(foundry.locator("#space")).hasText("payments-team");
         MicrocksPage.reviewOneExample(foundry);
         assertThat(foundry).hasCSS("background-color", NO_BACKGROUND);
         assertThat(foundry.locator("#space")).hasCSS("background-color", PAPER_SURFACE);
         page.evaluate("() => { window.sameMicrocksPage = true; }");

         microcks.switchTheme();

         LocatorAssertions.HasCSSOptions withinOneSecond = new LocatorAssertions.HasCSSOptions().setTimeout(1000);
         assertThat(foundry.locator("#space")).hasCSS("background-color", DEEP_INK_SURFACE, withinOneSecond);
         assertThat(foundry).hasCSS("background-color", NO_BACKGROUND);
         assertThat(
               foundry.getByRole(AriaRole.HEADING, new Locator.GetByRoleOptions().setName("Waiting for your decision")))
               .hasCSS("color", DEEP_INK_TEXT, withinOneSecond);
         assertEquals(true, page.evaluate("() => window.sameMicrocksPage === true"), "the same page, not reloaded");
         microcks.screenshot("foundry-module-deep-ink");

         microcks.switchTheme();
         assertThat(foundry.locator("#space")).hasCSS("background-color", PAPER_SURFACE, withinOneSecond);
      }
   }

   // AC-03 — Langue (NFR-008; PO 2026-12-04: intégré à Microcks, Foundry hérite
   // de la langue et du thème de Microcks) → Foundry parle la langue de la page
   // de Microcks, la suit quand elle change, et n'offre ni choix de langue ni
   // choix de couleurs
   @Test
   void AC03_foundrySpeaksMicrocksLanguageAndOffersNoChoiceOfItsOwn() {
      try (BrowserContext claires = MicrocksPage.browser(context.browser())) {
         Page page = claires.newPage();
         page.addInitScript("localStorage.setItem('foundry.language', 'en')");
         MicrocksPage microcks = MicrocksPage.signedIn(page);
         page.evaluate("document.documentElement.lang = 'fr'");

         Locator foundry = microcks.openFoundry(foundry());

         assertThat(foundry.getByRole(AriaRole.HEADING,
               new Locator.GetByRoleOptions().setName("En attente de votre décision"))).isVisible();
         assertThat(foundry.locator(".foundry")).hasAttribute("lang", "fr");
         assertEquals(null, foundry.getAttribute("lang"), "the element leaves its lang attribute to its host");
         assertThat(foundry.locator("#language")).hasCount(0);
         assertThat(foundry.locator("#theme")).hasCount(0);
         assertThat(page.locator(".nav-pf-vertical")).containsText("APIs | Services");
         microcks.screenshot("foundry-module-french");

         // Leaving Foundry removes its element, as the extension does when another
         // entry opens; coming back mounts a new one: only that one answers the
         // next change of language.
         page.evaluate("document.querySelector('microcks-foundry').remove()");
         assertThat(foundry).hasCount(0);
         microcks.openFoundry(foundry());
         assertThat(foundry.getByRole(AriaRole.HEADING,
               new Locator.GetByRoleOptions().setName("En attente de votre décision"))).isVisible();
         List<Request> labels = new CopyOnWriteArrayList<>();
         page.onRequest(request -> {
            if (request.url().endsWith("/api/messages")) {
               labels.add(request);
            }
         });

         page.evaluate("document.documentElement.lang = 'en'");
         assertThat(
               foundry.getByRole(AriaRole.HEADING, new Locator.GetByRoleOptions().setName("Waiting for your decision")))
               .isVisible();
         assertThat(foundry.locator(".foundry")).hasAttribute("lang", "en");
         page.waitForTimeout(500);
         assertEquals(1, labels.size(), "one element asks for the labels, not one per visit");
      }
   }

   private String foundry() {
      return index.toString().replaceAll("/$", "");
   }
}
