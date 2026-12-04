package io.github.qa.foundry.infrastructure.persistence.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The AI usage journal on disk (§11 Audit, §11 Isolation, story #57 AC-03):
 * each team space's calls in its own file, stamped, bounded, read back in the
 * order they were kept.
 */
class FileAiUsageJournalTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final Instant NOW = Instant.parse("2026-12-04T09:00:00Z");
   private static final AiCalled CALL = new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling",
         "POST /pastry request.body.price (price)", new AiScore(16, 25));

   @TempDir
   Path directory;

   private final FileAiUsageJournal journal() {
      return new FileAiUsageJournal(directory, Clock.fixed(NOW, ZoneOffset.UTC));
   }

   @Test
   void keepsEachCallOfATeamSpaceInItsOwnFileStampedWhenKept() {
      FileAiUsageJournal journal = journal();

      journal.record(PAYMENTS, CALL);

      assertEquals(List.of(new AiCallEntry(PAYMENTS, NOW, CALL)), journal.calls(PAYMENTS));
      assertEquals("0.64", journal.calls(PAYMENTS).get(0).call().score().text());
      assertEquals(List.of(), journal.calls(CLAIMS));
      assertEquals(List.of(PAYMENTS), journal.teamSpaces());
      assertTrue(Files.exists(directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE)));
   }

   @Test
   void readsTheCallsAgainAfterARestartAndSkipsAnUnreadableLine() throws IOException {
      journal().record(PAYMENTS, CALL);
      Files.writeString(directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE), "{torn",
            StandardCharsets.UTF_8, StandardOpenOption.APPEND);
      journal().record(PAYMENTS, CALL);

      assertEquals(2, journal().calls(PAYMENTS).size());
   }

   @Test
   void cutsTheInputModelAndSkillToTheirBound() {
      FileAiUsageJournal journal = journal();

      journal.record(PAYMENTS, new AiCalled(new AiProvider("openai"), "m".repeat(100), "s".repeat(100),
            "i".repeat(3000), new AiScore(0, 1)));

      AiCalled kept = journal.calls(PAYMENTS).get(0).call();
      assertEquals(FileAiUsageJournal.LONGEST_NAME, kept.model().length());
      assertEquals(FileAiUsageJournal.LONGEST_NAME, kept.skill().length());
      assertEquals(FileAiUsageJournal.LONGEST_INPUT, kept.input().length());
   }

   @Test
   void keepsTheLatestThousandCallsAndAFullFileBecomesThePreviousOne() throws IOException {
      FileAiUsageJournal journal = journal();
      Path file = directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE);
      IntStream.range(0, 1001).forEach(call -> journal.record(PAYMENTS, CALL));
      assertEquals(FileAiUsageJournal.LATEST, journal.calls(PAYMENTS).size());

      Files.writeString(file, " ".repeat((int) FileAiUsageJournal.LARGEST_FILE) + "\n", StandardCharsets.UTF_8,
            StandardOpenOption.APPEND);
      journal.record(PAYMENTS, CALL);

      assertTrue(Files.size(file) < 1024, "the full file was not set aside: " + Files.size(file));
      assertTrue(Files.size(
            directory.resolve("payments-team").resolve(FileAiUsageJournal.PREVIOUS)) > FileAiUsageJournal.LARGEST_FILE);
      assertEquals(FileAiUsageJournal.LATEST, journal.calls(PAYMENTS).size());
   }

   @Test
   void listsOnlyTheFoldersOfTeamSpacesHoldingAJournal() throws IOException {
      Files.createDirectories(directory.resolve("Not A Space"));
      Files.createDirectories(directory.resolve("orders-team"));
      Files.writeString(directory.resolve("orders-team").resolve("decisions.jsonl"), "{}\n");
      journal().record(CLAIMS, CALL);

      assertEquals(List.of(CLAIMS), journal().teamSpaces());
      assertEquals(List.of(), new FileAiUsageJournal(directory.resolve("absent"), Clock.systemUTC()).teamSpaces());
   }
}
