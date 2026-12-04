package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.cli.FoundryCli;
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
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;
import java.util.zip.ZipInputStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * {@code foundry review} from list to download (E5.4), against this Foundry
 * instance at its test address, as Claire: the list numbers the items as the
 * Review screen does, each decision comes back with its line, the preview
 * prints the files, the changes and the checks, a saved description is the one
 * the screen shows, and the approved proposal downloads as its archive. A
 * refusal of the instance ends with 1 and its message.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "payments-team")
class ReviewCommandsJourneyIT {
   @TestHTTPResource("/")
   URL index;

   @TempDir
   Path workspace;

   @Test
   void claireReviewsAProposalFromListToDownloadWithTheCli() throws IOException {
      String proposal = generated();

      Run list = foundry("review", "list", "--proposal", proposal);
      assertEquals(0, list.exitCode(), list.errors());
      assertTrue(list.output().startsWith("Proposal " + proposal + ": API Pastry 2.0"), list.output());
      long items = list.output().lines().filter(line -> line.startsWith("#")).count();
      assertTrue(list.output().contains("#1  pending  "), list.output());
      assertTrue(list.output().lines().filter(line -> line.startsWith("#"))
            .anyMatch(line -> line.matches(".*\\)  [01]\\.\\d{2}( below the threshold)?$")), list.output());
      assertTrue(list.output().contains("0 accepted · 0 rejected · " + items + " pending"), list.output());

      Run rejected = foundry("review", "reject", "--proposal", proposal, "--item", "1", "--reason", "doublon");
      assertEquals(0, rejected.exitCode(), rejected.errors());
      assertTrue(rejected.output().startsWith("#1  rejected  "), rejected.output());
      for (long number = 2; number <= items; number++) {
         assertEquals(0,
               foundry("review", "accept", "--proposal", proposal, "--item", String.valueOf(number)).exitCode());
      }
      assertTrue(foundry("review", "list", "--proposal", proposal).output()
            .contains((items - 1) + " accepted · 1 rejected · 0 pending"));

      Run preview = foundry("review", "preview", "--proposal", proposal);
      assertEquals(0, preview.exitCode(), preview.errors());
      assertTrue(preview.output().contains("examples/api-pastry-2.0.examples.yaml  +"), preview.output());
      assertEquals(6, preview.output().lines().filter(line -> line.endsWith(" : passed")).count(), preview.output());

      Path body = Files.writeString(workspace.resolve("body.md"), "Relu par Claire.");
      Run described = foundry("review", "describe", "--proposal", proposal, "--title", "Pastry examples", "--body-file",
            body.toString());
      assertEquals(0, described.exitCode(), described.errors());
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}/pull-request-description", proposal).then()
            .statusCode(200).body("title", equalTo("Pastry examples")).body("body", equalTo("Relu par Claire."));

      Run approved = foundry("review", "approve", "--proposal", proposal);
      assertEquals(0, approved.exitCode(), approved.errors());
      Path archive = workspace.resolve("pastry.zip");
      Run downloaded = foundry("review", "download", "--proposal", proposal, "--output", archive.toString());
      assertEquals(0, downloaded.exitCode(), downloaded.errors());
      assertEquals(List.of("examples/api-pastry-2.0.examples.yaml"), entries(archive));
   }

   @Test
   @TestSecurity(user = "Claire", roles = "confidence-invalid-team")
   void theListWarnsWhenTheThresholdOfTheTeamSpaceIsNotValid() {
      Run list = foundry("review", "list", "--proposal", generated());

      assertEquals(0, list.exitCode(), list.errors());
      assertTrue(list.output().contains("Warning: the confidence threshold of .foundry/config.yaml is not valid"),
            list.output());
   }

   @Test
   @TestSecurity(user = "Karim", roles = "auto-accept-team")
   void theListNamesTheItemsTheTeamRuleAcceptedAndCountsThemAccepted() {
      Run list = foundry("review", "list", "--proposal", generated());

      assertEquals(0, list.exitCode(), list.errors());
      assertFalse(list.output().contains("Warning"), list.output());
      long automatic = list.output().lines().filter(line -> line.contains("  accepted by team rule  ")).count();
      assertTrue(automatic > 0, list.output());
      assertTrue(list.output().contains(automatic + " accepted · 0 rejected"), list.output());
   }

   @Test
   void aRefusalOfTheInstanceEndsWithOneAndItsMessage() {
      String proposal = generated();

      Run early = foundry("review", "download", "--proposal", proposal, "--output",
            workspace.resolve("early.zip").toString());
      Run unknown = foundry("review", "accept", "--proposal", proposal, "--item", "999");
      Run inFrench = foundry("review", "approve", "--proposal", proposal, "--language", "fr");

      assertEquals(1, early.exitCode(), early.errors());
      assertTrue(early.errors().contains("approved"), early.errors());
      assertEquals(1, inFrench.exitCode(), inFrench.errors());
      assertTrue(inFrench.errors().contains("en attente"), "refused in the person's language: " + inFrench.errors());
      assertEquals(64, unknown.exitCode(), unknown.errors());
      assertTrue(unknown.errors().contains("no item #999 in the proposal " + proposal), unknown.errors());
   }

   private static String generated() {
      return given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "nominal").when().post("/api/proposals").then().statusCode(201).extract()
            .path("proposalId");
   }

   private Run foundry(String... arguments) {
      String[] withFoundry = Stream.concat(Stream.of(arguments), Stream.of("--foundry-url", index.toString()))
            .toArray(String[]::new);
      ByteArrayOutputStream output = new ByteArrayOutputStream();
      ByteArrayOutputStream errors = new ByteArrayOutputStream();
      int exitCode = new FoundryCli().run(withFoundry, new PrintStream(output, true, StandardCharsets.UTF_8),
            new PrintStream(errors, true, StandardCharsets.UTF_8), Map.of());
      return new Run(exitCode, output.toString(StandardCharsets.UTF_8), errors.toString(StandardCharsets.UTF_8));
   }

   private static List<String> entries(Path archive) throws IOException {
      try (ZipInputStream zip = new ZipInputStream(Files.newInputStream(archive))) {
         return Stream.generate(() -> next(zip)).takeWhile(name -> name != null).toList();
      }
   }

   private static String next(ZipInputStream zip) {
      try {
         return Optional.ofNullable(zip.getNextEntry()).map(entry -> entry.getName()).orElse(null);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private record Run(int exitCode, String output, String errors) {
   }
}
