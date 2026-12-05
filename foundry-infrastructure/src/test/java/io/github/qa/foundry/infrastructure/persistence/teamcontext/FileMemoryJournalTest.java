package io.github.qa.foundry.infrastructure.persistence.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.teamcontext.port.TeamMemoryFull;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.domain.teamcontext.TeamMemory;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The memory journal of each team space (E4.2, PRD H1), one JSON line per
 * confirmation or discard beside the decision journal (§11 Audit, §11
 * Isolation).
 */
class FileMemoryJournalTest {
   private static final Clock NOON = Clock.fixed(Instant.parse("2026-12-04T12:00:00Z"), ZoneOffset.UTC);
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-qa-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final LearnedValue CUSTOMER = LearnedValue.named("customer.id", "CUS-20931").orElseThrow();

   @TempDir
   Path directory;

   @Test
   void eachEntryIsOneLineOfItsTeamSpaceJournalReadBackInOrder() throws IOException {
      FileMemoryJournal journal = new FileMemoryJournal(directory, NOON);

      journal.record(PAYMENTS, MemoryEntry.confirmed(CUSTOMER, "p1"), "claire");
      journal.record(PAYMENTS, MemoryEntry.discarded(CUSTOMER), "karim");

      assertEquals(
            List.of("{\"field\":\"customer.id\",\"value\":\"CUS-20931\",\"verdict\":\"CONFIRMED\","
                  + "\"proposal\":\"p1\",\"author\":\"claire\",\"at\":\"2026-12-04T12:00:00Z\"}"),
            Files.readAllLines(directory.resolve("payments-qa-team").resolve("memory.jsonl")));
      assertEquals(
            List.of("{\"field\":\"customer.id\",\"value\":\"CUS-20931\",\"verdict\":\"DISCARDED\","
                  + "\"proposal\":\"\",\"author\":\"karim\",\"at\":\"2026-12-04T12:00:00Z\"}"),
            Files.readAllLines(directory.resolve("payments-qa-team").resolve("memory-discards.jsonl")));
      assertEquals(new TeamMemory(List.of(MemoryEntry.discarded(CUSTOMER), MemoryEntry.confirmed(CUSTOMER, "p1"))),
            new FileMemoryJournal(directory, NOON).memory(PAYMENTS));
      assertEquals(new TeamMemory(List.of()), journal.memory(CLAIMS));
   }

   @Test
   void aLineItCannotReadOrOutOfBoundsIsSkipped() throws IOException {
      Path file = Files.createDirectories(directory.resolve("payments-qa-team")).resolve("memory.jsonl");
      Files.writeString(file,
            String.join("\n", "not json", "{\"field\":\"customer id\",\"value\":\"x\"," + "\"verdict\":\"CONFIRMED\"}",
                  "{\"field\":\"customer.id\",\"value\":\"x\",\"verdict\":\"FORGOTTEN\"}", "",
                  "{\"field\":\"customer.id\",\"value\":\"CUS-20931\",\"verdict\":\"CONFIRMED\",\"extra\":1}") + "\n");

      assertEquals(new TeamMemory(List.of(MemoryEntry.confirmed(CUSTOMER, ""))),
            new FileMemoryJournal(directory, NOON).memory(PAYMENTS));
   }

   @Test
   void onlyTheTailOfALongJournalIsRead() throws IOException {
      Path file = Files.createDirectories(directory.resolve("payments-qa-team")).resolve("memory.jsonl");
      String old = "{\"field\":\"customer.id\",\"value\":\"CUS-00000\",\"verdict\":\"CONFIRMED\"}\n";
      try (var out = Files.newBufferedWriter(file, StandardCharsets.UTF_8)) {
         for (long written = 0; written <= FileMemoryJournal.TAIL; written += old.length()) {
            out.write(old);
         }
      }
      FileMemoryJournal journal = new FileMemoryJournal(directory, NOON);
      journal.record(PAYMENTS, MemoryEntry.confirmed(CUSTOMER, "p1"), "claire");

      TeamMemory memory = journal.memory(PAYMENTS);

      assertEquals(MemoryEntry.confirmed(CUSTOMER, "p1"), memory.entries().getLast());
      int oldRead = memory.entries().size() - 1;
      assertTrue(
            oldRead >= FileMemoryJournal.TAIL / old.length() - 2 && oldRead < FileMemoryJournal.TAIL / old.length(),
            "old lines read: " + oldRead);
      Files.writeString(file, "", StandardOpenOption.TRUNCATE_EXISTING);
      assertEquals(new TeamMemory(List.of()), journal.memory(PAYMENTS));
   }

   // AC-03: a discard is never cut with the old confirmations, so a value
   // discarded for good never comes back however long the journal grows
   @Test
   void aDiscardIsKeptHoweverLongTheConfirmationsGrow() throws IOException {
      FileMemoryJournal journal = new FileMemoryJournal(directory, NOON);
      journal.record(PAYMENTS, MemoryEntry.discarded(CUSTOMER), "karim");
      Path confirmations = directory.resolve("payments-qa-team").resolve("memory.jsonl");
      String line = "{\"field\":\"order.id\",\"value\":\"ORD-1\",\"verdict\":\"CONFIRMED\",\"proposal\":\"p\"}\n";
      try (var out = Files.newBufferedWriter(confirmations, StandardCharsets.UTF_8, StandardOpenOption.CREATE,
            StandardOpenOption.APPEND)) {
         for (long written = 0; written <= FileMemoryJournal.TAIL; written += line.length()) {
            out.write(line);
         }
      }

      assertTrue(journal.memory(PAYMENTS).discards(CUSTOMER));
   }

   @Test
   void aDiscardBeyondTheBoundIsRefusedAndOnlyTheFirstBytesOfAnOverlongFileAreRead() throws IOException {
      FileMemoryJournal journal = new FileMemoryJournal(directory, NOON);
      journal.record(PAYMENTS, MemoryEntry.discarded(CUSTOMER), "karim");
      Path discards = directory.resolve("payments-qa-team").resolve("memory-discards.jsonl");
      String line = "{\"field\":\"order.id\",\"value\":\"ORD-1\",\"verdict\":\"DISCARDED\",\"proposal\":\"\"}\n";
      try (var out = Files.newBufferedWriter(discards, StandardCharsets.UTF_8, StandardOpenOption.APPEND)) {
         for (long written = 0; written <= FileMemoryJournal.MOST_DISCARDS; written += line.length()) {
            out.write(line);
         }
      }
      LearnedValue late = LearnedValue.named("order.id", "ORD-2").orElseThrow();
      long before = Files.size(discards);

      assertThrows(TeamMemoryFull.class, () -> journal.record(PAYMENTS, MemoryEntry.discarded(late), "karim"));
      assertEquals(before, Files.size(discards));
      Files.writeString(discards,
            "{\"field\":\"order.id\",\"value\":\"ORD-2\",\"verdict\":\"DISCARDED\",\"proposal\":\"\"}\n",
            StandardOpenOption.APPEND);
      TeamMemory memory = journal.memory(PAYMENTS);
      assertTrue(memory.discards(CUSTOMER));
      assertFalse(memory.discards(late), "a line beyond the bound was read");
   }
}
