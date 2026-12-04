package io.github.qa.foundry.infrastructure.persistence.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.NamingOrigin;
import io.github.qa.foundry.domain.design.PathConfirmation;
import io.github.qa.foundry.domain.design.PathCorrection;
import io.github.qa.foundry.domain.design.PathDecisionStamp;
import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.Arrays;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The path decisions journal keeps every decision, in order, per team space,
 * and a new journal on the same directory reads them back: a correction
 * survives a restart and applies to the calls that follow (E2.12).
 */
class FilePathDecisionJournalTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId ORDERS = new TeamSpaceId("orders-team");

   @TempDir
   Path directory;

   @Test
   void readsBackEveryDecisionInOrderAfterARestart() {
      PathPatternDecided confirmed = confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z");
      PathPatternDecided corrected = new PathPatternDecided(
            new PathCorrection(pattern("/orders/{orderId}"), pattern("/orders/history")),
            new PathDecisionStamp(new Decider("karim"), Instant.parse("2026-12-03T15:02:00Z")));
      FilePathDecisionJournal journal = new FilePathDecisionJournal(directory);
      journal.record(PAYMENTS, confirmed);
      journal.record(PAYMENTS, corrected);

      assertEquals(List.of(confirmed, corrected), new FilePathDecisionJournal(directory).decisions(PAYMENTS));
   }

   @Test
   void aTeamSpaceReadsOnlyItsOwnJournal() {
      FilePathDecisionJournal journal = new FilePathDecisionJournal(directory);
      journal.record(ORDERS, confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z"));

      assertEquals(List.of(), journal.decisions(PAYMENTS));
      assertEquals(1, journal.decisions(ORDERS).size());
   }

   @Test
   void skipsALineItCannotReadAndIgnoresAFieldItDoesNotKnow() throws IOException {
      append("{\"decision\":\"CONFIRMED\",\"pattern\":\"/carts/{cartId}\",\"decider\":\"karim\","
            + "\"decidedAt\":\"2026-12-03T15:01:00Z\",\"note\":\"later field\"}");
      append("{\"decision\":\"MERGED\",\"pattern\":\"/carts/{cartId}\",\"decider\":\"karim\","
            + "\"decidedAt\":\"2026-12-03T15:02:00Z\"}");
      append("{\"decision\":\"CORRECTED\",\"pattern\":\"/carts/{cartId}\",\"corrected\":\"/baskets/{id}\","
            + "\"decider\":\"karim\",\"decidedAt\":\"2026-12-03T15:03:00Z\"}");
      append("{\"decision\":\"CONFIRMED\",\"pattern\":");

      assertEquals(List.of(confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z")),
            new FilePathDecisionJournal(directory).decisions(PAYMENTS));
   }

   @Test
   void closesALineTornByACrashBeforeTheNextDecision() throws IOException {
      append("{\"decision\":\"CONFIRMED\",\"pattern\":");
      Path file = directory.resolve("payments-team").resolve("path-decisions.jsonl");
      Files.writeString(file, Files.readString(file).strip(), StandardCharsets.UTF_8);
      PathPatternDecided confirmed = confirmed("/carts/{cartId}", "2026-12-03T15:04:00Z");
      FilePathDecisionJournal journal = new FilePathDecisionJournal(directory);
      journal.record(PAYMENTS, confirmed);
      journal.record(PAYMENTS, confirmed);

      assertEquals(List.of(confirmed, confirmed), journal.decisions(PAYMENTS));
      assertEquals(3, Files.readAllLines(file).size());
   }

   @Test
   void readsTheEarlierLinesWhenTheLastIsCutInTheMiddleOfACharacter() throws IOException {
      PathPatternDecided confirmed = confirmed("/carts/{cartId}", "2026-12-03T15:05:00Z");
      FilePathDecisionJournal journal = new FilePathDecisionJournal(directory);
      journal.record(PAYMENTS, confirmed);
      Path file = directory.resolve("payments-team").resolve("path-decisions.jsonl");
      byte[] torn = "{\"decision\":\"CONFIRMED\",\"pattern\":\"/caf\u00e9".getBytes(StandardCharsets.UTF_8);
      Files.write(file, Arrays.copyOf(torn, torn.length - 1), StandardOpenOption.APPEND);

      assertEquals(List.of(confirmed), journal.decisions(PAYMENTS));
      journal.record(PAYMENTS, confirmed);
      assertEquals(List.of(confirmed, confirmed), journal.decisions(PAYMENTS));
   }

   private void append(String line) throws IOException {
      Path file = directory.resolve("payments-team").resolve("path-decisions.jsonl");
      Files.createDirectories(file.getParent());
      Files.writeString(file, line + "\n", StandardCharsets.UTF_8, StandardOpenOption.CREATE,
            StandardOpenOption.APPEND);
   }

   private static PathPatternDecided confirmed(String text, String at) {
      return new PathPatternDecided(new PathConfirmation(pattern(text)),
            new PathDecisionStamp(new Decider("karim"), Instant.parse(at)));
   }

   private static PathPattern pattern(String text) {
      return PathPattern.parse(text, NamingOrigin.person());
   }
}
