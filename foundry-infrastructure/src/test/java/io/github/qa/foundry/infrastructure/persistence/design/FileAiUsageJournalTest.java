package io.github.qa.foundry.infrastructure.persistence.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCallReason;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.nio.file.attribute.FileTime;
import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;
import java.util.concurrent.TimeUnit;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The AI usage journal on disk (§11 Audit, §11 Isolation, story #57 AC-03):
 * each team space's calls in its own file, stamped, bounded, read back one at a
 * time in the order they were kept and only since the time asked; a failure
 * answered false, never an error; team spaces written and read from many
 * threads at once.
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

      assertEquals(List.of(new AiCallEntry(PAYMENTS, NOW, CALL)), calls(journal, PAYMENTS));
      assertEquals("0.64", calls(journal, PAYMENTS).get(0).call().score().text());
      assertEquals(List.of(), calls(journal, CLAIMS));
      assertEquals(List.of(PAYMENTS), journal.teamSpaces());
      assertTrue(Files.exists(directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE)));
   }

   @Test
   void readsTheCallsAgainAfterARestartAndSkipsAnUnreadableLine() throws IOException {
      journal().record(PAYMENTS, CALL);
      Files.writeString(directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE), "{torn",
            StandardCharsets.UTF_8, StandardOpenOption.APPEND);
      journal().record(PAYMENTS, CALL);

      assertEquals(2, calls(journal(), PAYMENTS).size());
   }

   @Test
   void keepsWhyACallWasMadeAndReadsALineWithoutReasonAsACallAboutUnwrittenGaps() throws IOException {
      AiCalled regeneration = new AiCalled(CALL.provider(), CALL.model(), CALL.skill(), CALL.input(), CALL.score(),
            AiCallReason.REQUESTED_REGENERATION);
      journal().record(PAYMENTS, regeneration);
      Files.writeString(directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE),
            "{\"at\":\"2026-12-04T09:00:00Z\",\"provider\":\"openai\",\"model\":\"gpt-4o-mini\",\"skill\":\"gap-filling\","
                  + "\"input\":\"x\",\"accepted\":1,\"asked\":1}\n",
            StandardCharsets.UTF_8, StandardOpenOption.APPEND);

      assertEquals(List.of(AiCallReason.REQUESTED_REGENERATION, AiCallReason.UNWRITTEN_GAPS),
            calls(journal(), PAYMENTS).stream().map(entry -> entry.call().reason()).toList());
   }

   @Test
   void cutsTheInputModelAndSkillToTheirBound() {
      FileAiUsageJournal journal = journal();

      journal.record(PAYMENTS, new AiCalled(new AiProvider("openai"), "m".repeat(100), "s".repeat(600),
            "i".repeat(3000), new AiScore(0, 1)));

      AiCalled kept = calls(journal, PAYMENTS).get(0).call();
      assertEquals(FileAiUsageJournal.LONGEST_NAME, kept.model().length());
      assertEquals(FileAiUsageJournal.LONGEST_SKILL, kept.skill().length());
      assertEquals(FileAiUsageJournal.LONGEST_INPUT, kept.input().length());
   }

   @Test
   void aFullFileBecomesThePreviousOneAndBothAreRead() throws IOException {
      FileAiUsageJournal journal = journal();
      Path file = directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE);
      IntStream.range(0, 1001).forEach(call -> journal.record(PAYMENTS, CALL));
      assertEquals(1001, calls(journal, PAYMENTS).size());

      Files.writeString(file, " ".repeat((int) FileAiUsageJournal.LARGEST_FILE) + "\n", StandardCharsets.UTF_8,
            StandardOpenOption.APPEND);
      journal.record(PAYMENTS, CALL);

      assertTrue(Files.size(file) < 1024, "the full file was not set aside: " + Files.size(file));
      assertTrue(Files.size(
            directory.resolve("payments-team").resolve(FileAiUsageJournal.PREVIOUS)) > FileAiUsageJournal.LARGEST_FILE);
      assertEquals(1002, calls(journal, PAYMENTS).size());
   }

   @Test
   void givesOnlyTheCallsKeptSinceTheTimeAskedWithoutParsingTheOthers() {
      new FileAiUsageJournal(directory, Clock.fixed(NOW.minusSeconds(60), ZoneOffset.UTC)).record(PAYMENTS, CALL);
      journal().record(PAYMENTS, CALL);
      List<AiCallEntry> read = new ArrayList<>();

      assertTrue(journal().read(PAYMENTS, NOW, read::add));

      assertEquals(List.of(new AiCallEntry(PAYMENTS, NOW, CALL)), read);
      assertTrue(FileAiUsageJournal.keptBefore("{\"at\":\"2026-12-04T08:59:00Z\",\"provider\":\"openai\"}", NOW));
      assertFalse(FileAiUsageJournal.keptBefore("{\"at\":\"2026-12-04T09:00:00Z\",\"provider\":\"openai\"}", NOW));
      assertFalse(FileAiUsageJournal.keptBefore("{\"at\":\"yesterday\"}", NOW));
      assertFalse(FileAiUsageJournal.keptBefore("{\"at\":\"2026-12-04T08:59:00Z", NOW));
      assertFalse(FileAiUsageJournal.keptBefore("{\"provider\":\"openai\",\"at\":\"2026-12-04T08:59:00Z\"}", NOW));
   }

   @Test
   void doesNotOpenAPreviousFileLastWrittenBeforeTheTimeAsked() throws IOException {
      journal().record(PAYMENTS, CALL);
      Path previous = directory.resolve("payments-team").resolve(FileAiUsageJournal.PREVIOUS);
      Files.copy(directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE), previous);
      Files.setLastModifiedTime(previous, FileTime.from(NOW.minusSeconds(1)));

      assertEquals(1, calls(journal(), PAYMENTS, NOW).size());
      Files.setLastModifiedTime(previous, FileTime.from(NOW));
      assertEquals(2, calls(journal(), PAYMENTS, NOW).size());
   }

   @Test
   void aCallThatCannotBeAppendedIsAnsweredFalseNeverAnError() throws IOException {
      Path notADirectory = Files.writeString(directory.resolve("file"), "");

      assertFalse(new FileAiUsageJournal(notADirectory, Clock.systemUTC()).record(PAYMENTS, CALL));
      assertTrue(journal().record(PAYMENTS, CALL));
   }

   @Test
   void aJournalThatCannotBeReadIsAnsweredFalseNeverAnError() throws IOException {
      Files.createDirectories(directory.resolve("payments-team").resolve(FileAiUsageJournal.FILE));

      assertFalse(journal().read(PAYMENTS, Instant.MIN, entry -> {
      }));
   }

   @Test
   void spacesAreWrittenAndReadAtOnceFromManyThreads() throws Exception {
      FileAiUsageJournal journal = journal();
      ExecutorService threads = Executors.newFixedThreadPool(8);
      try {
         List<Future<Boolean>> done = new ArrayList<>();
         for (int call = 0; call < 200; call++) {
            TeamSpaceId space = call % 2 == 0 ? PAYMENTS : CLAIMS;
            done.add(threads.submit(() -> journal.record(space, CALL)));
            done.add(threads.submit(() -> journal.read(space, Instant.MIN, entry -> {
            })));
         }
         for (Future<Boolean> each : done) {
            assertTrue(each.get(30, TimeUnit.SECONDS));
         }
      } finally {
         threads.shutdownNow();
      }
      assertEquals(100, calls(journal, PAYMENTS).size());
      assertEquals(100, calls(journal, CLAIMS).size());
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

   private static List<AiCallEntry> calls(FileAiUsageJournal journal, TeamSpaceId teamSpaceId) {
      return calls(journal, teamSpaceId, Instant.MIN);
   }

   private static List<AiCallEntry> calls(FileAiUsageJournal journal, TeamSpaceId teamSpaceId, Instant since) {
      List<AiCallEntry> read = new ArrayList<>();
      assertTrue(journal.read(teamSpaceId, since, read::add));
      return read;
   }
}
