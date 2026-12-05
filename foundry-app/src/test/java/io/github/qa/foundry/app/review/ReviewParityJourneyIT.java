package io.github.qa.foundry.app.review;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.github.qa.foundry.app.review.ReviewScreen.row;
import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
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
import io.restassured.path.json.JsonPath;
import java.io.ByteArrayOutputStream;
import java.io.PrintStream;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Map;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * AC-03 — Parité avec la CLI (FR-504, E5.4): every decision Claire takes on the
 * Review screen, {@code foundry review} takes on another proposal of the same
 * contract, and the journal holds the same decisions; every action of the
 * Review screen and of the preview has its {@code foundry review} command. The
 * CLI calls this Foundry instance at its test address, as Claire.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "payments-team")
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
class ReviewParityJourneyIT {
   /** Each action a person takes on the screens, and the command that takes it. */
   private static final Map<String, String> COMMAND_OF_ACTION = Map.of("Accept", "accept", "Edit", "correct", "Reject",
         "reject", "Preview", "preview", "Approve", "approve", "Save the description", "describe", "Download ZIP",
         "download");
   /**
    * The actions a command of its own takes, not one of {@code foundry review}:
    * the pull request opened from the preview is {@code foundry pr} (E1.5, E5.4).
    */
   private static final Map<String, String> OWN_COMMAND_OF_ACTION = Map.of("Open PR on GitHub", "pr");

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   @Test
   void AC03_theCliTakesExactlyTheDecisionsOfTheReviewScreen() {
      try (BrowserContext claires = ReviewScreen.browser(context.browser())) {
         Page page = claires.newPage();
         page.navigate(index + "#generate");
         page.getByLabel("Contract", new Page.GetByLabelOptions().setExact(true))
               .setInputFiles(ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT));
         page.getByLabel("Boundary values").check();
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Generate examples")).click();
         String onScreen = page.locator(".proposal-id code").textContent();
         String inCli = generatedAsTheScreenDid();

         Locator accepted = row(page, "GET /pastry/{name}", "nominal");
         Locator corrected = row(page, "PATCH /pastry/{name}", "boundary.values price 0.01");
         Locator rejected = row(page, "PATCH /pastry/{name}", "nominal");
         accepted.getByRole(AriaRole.BUTTON, exact("Accept")).click();
         assertThat(accepted.locator(".verdict")).isVisible();
         corrected.getByRole(AriaRole.BUTTON, exact("Edit")).click();
         corrected.getByLabel("request.body.price").fill("0.10");
         corrected.getByRole(AriaRole.BUTTON, exact("Save the correction")).click();
         assertThat(corrected.locator(".corrected")).isVisible();
         rejected.getByRole(AriaRole.BUTTON, exact("Reject")).click();
         rejected.getByLabel("Reason").fill("doublon");
         rejected.getByRole(AriaRole.BUTTON, exact("Reject with this reason")).click();
         assertThat(rejected.locator(".verdict")).isVisible();

         assertEquals(0, foundry("review", "accept", "--proposal", inCli, "--item", number(accepted)));
         assertEquals(0, foundry("review", "correct", "--proposal", inCli, "--item", number(corrected), "--path",
               "request.body.price", "--value", "0.10"));
         assertEquals(0,
               foundry("review", "reject", "--proposal", inCli, "--item", number(rejected), "--reason", "doublon"));

         List<String> decidedOnScreen = journal(onScreen);
         assertEquals(3, decidedOnScreen.size(), "the screen journaled its three decisions: " + decidedOnScreen);
         assertEquals(decidedOnScreen, journal(inCli));

         everyActionOfTheScreensHasItsCommand(page);
      }
   }

   private void everyActionOfTheScreensHasItsCommand(Page page) {
      List<String> actions = actionsOf(page).toList();
      page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Preview").setExact(true)).click();
      assertThat(page.locator("#preview-checks tbody tr")).hasCount(6);
      List<String> previewActions = actionsOf(page).toList();
      String help = help();
      Stream.concat(actions.stream(), previewActions.stream()).distinct()
            .filter(action -> !OWN_COMMAND_OF_ACTION.containsKey(action)).forEach(action -> {
               assertTrue(COMMAND_OF_ACTION.containsKey(action),
                     "the screen offers « " + action + " », which no command takes");
               assertTrue(help.contains(COMMAND_OF_ACTION.get(action)), "foundry review has no command "
                     + COMMAND_OF_ACTION.get(action) + " for « " + action + " »: " + help);
            });
      Stream.concat(actions.stream(), previewActions.stream()).distinct().filter(OWN_COMMAND_OF_ACTION::containsKey)
            .forEach(action -> assertEquals(0, helpOf(OWN_COMMAND_OF_ACTION.get(action)), "the screen offers « "
                  + action + " », which no command foundry " + OWN_COMMAND_OF_ACTION.get(action) + " takes"));
      assertFalse(actions.isEmpty());
   }

   /**
    * The exit code of {@code foundry <command> --help}: 0 when the command exists.
    */
   private static int helpOf(String command) {
      return new FoundryCli().run(new String[]{command, "--help"}, new PrintStream(new ByteArrayOutputStream()),
            new PrintStream(new ByteArrayOutputStream()), Map.of());
   }

   /**
    * The actions of the screen: every enabled button and link of the review and
    * the preview, but the controls that only show (a filter, an example, a file, a
    * tab, going back) or that confirm an action already named.
    */
   private static Stream<String> actionsOf(Page page) {
      List<String> showOnly = List.of("Generate", "Review", "Back", "Cancel", "Reject with this reason",
            "Save the correction");
      return page
            .locator("section.review button:enabled, section.review a, section.preview button:enabled, "
                  + "section.preview a")
            .all().stream().filter(control -> control.isVisible())
            .filter(control -> !List.of("filter", "item-name", "file", "link")
                  .contains(String.valueOf(control.getAttribute("class")).split(" ")[0]))
            .map(control -> control.innerText().trim()).filter(name -> !showOnly.contains(name));
   }

   private String generatedAsTheScreenDid() {
      return given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "nominal").multiPart("technique", "declared-error")
            .multiPart("technique", "boundary-values").when().post("/api/proposals").then().statusCode(201).extract()
            .path("proposalId");
   }

   /**
    * The decisions of a proposal, as the journal keeps them, without their time.
    */
   private static List<String> journal(String proposal) {
      JsonPath history = given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions")
            .then().statusCode(200).extract().jsonPath();
      return history.<Map<String, String>>getList("entries").stream()
            .map(entry -> String.join(" | ", entry.get("operation"), entry.get("itemName"), entry.get("decision"),
                  entry.get("reason"), entry.get("reviewer")))
            .toList();
   }

   private static String number(Locator row) {
      return row.locator(".number").textContent().replace("#", "").trim();
   }

   private int foundry(String... arguments) {
      String[] withFoundry = Stream.concat(Stream.of(arguments), Stream.of("--foundry-url", index.toString()))
            .toArray(String[]::new);
      ByteArrayOutputStream errors = new ByteArrayOutputStream();
      int exitCode = new FoundryCli().run(withFoundry, new PrintStream(new ByteArrayOutputStream()),
            new PrintStream(errors, true, StandardCharsets.UTF_8), Map.of());
      assertEquals("", errors.toString(StandardCharsets.UTF_8), "foundry " + String.join(" ", arguments));
      return exitCode;
   }

   private static String help() {
      ByteArrayOutputStream output = new ByteArrayOutputStream();
      new FoundryCli().run(new String[]{"review", "--help"}, new PrintStream(output, true, StandardCharsets.UTF_8),
            new PrintStream(new ByteArrayOutputStream()), Map.of());
      return output.toString(StandardCharsets.UTF_8);
   }

   private static Locator.GetByRoleOptions exact(String name) {
      return new Locator.GetByRoleOptions().setName(name).setExact(true);
   }
}
