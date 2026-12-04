package io.github.qa.foundry.infrastructure.persistence.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.DivergenceChoice;
import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.design.DivergenceField;
import io.github.qa.foundry.domain.design.DivergenceKey;
import io.github.qa.foundry.domain.design.DivergenceLocation;
import io.github.qa.foundry.domain.design.DivergencePlace;
import io.github.qa.foundry.domain.design.DivergencePoint;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.DivergenceStamp;
import io.github.qa.foundry.domain.design.DivergenceSubject;
import io.github.qa.foundry.domain.design.DivergenceVerdict;
import io.github.qa.foundry.domain.design.FieldPath;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The divergence decisions journal keeps every decision, in order, per team
 * space, names only, and a new journal on the same directory reads them back,
 * at most the limit asked (E2.10, §11 Audit).
 */
class FileDivergenceDecisionJournalTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId SHOP = new TeamSpaceId("shop-team");

   @TempDir
   Path directory;

   @Test
   void readsBackEveryDecisionInOrderAfterARestart() {
      DivergenceDecided status = decided("201", DivergenceLocation.BODY, List.of("status"),
            DivergenceRule.VALUE_OUTSIDE_ENUM, DivergenceChoice.CONTRACT_OUTDATED, "2026-12-04T10:01:00Z");
      DivergenceDecided email = decided("request", DivergenceLocation.BODY, List.of("customer", "email"),
            DivergenceRule.REQUIRED_FIELD_ABSENT, DivergenceChoice.IMPLEMENTATION_SUSPECT, "2026-12-04T10:02:00Z");
      DivergenceDecided accepted = decided("202", DivergenceLocation.STATUS, List.of(),
            DivergenceRule.STATUS_NOT_DECLARED, DivergenceChoice.RULE_IGNORED, "2026-12-04T10:03:00Z");
      FileDivergenceDecisionJournal journal = new FileDivergenceDecisionJournal(directory);
      List.of(status, email, accepted).forEach(decided -> keep(PAYMENTS, decided));

      assertEquals(List.of(status, email, accepted),
            new FileDivergenceDecisionJournal(directory).decisions(PAYMENTS, 10));
      assertEquals(List.of(status, email), journal.decisions(PAYMENTS, 2));
   }

   @Test
   void aTeamSpaceReadsOnlyItsOwnJournal() {
      FileDivergenceDecisionJournal journal = new FileDivergenceDecisionJournal(directory);
      keep(SHOP, status("2026-12-04T10:01:00Z"));

      assertEquals(List.of(), journal.decisions(PAYMENTS, 10));
      assertEquals(1, journal.decisions(SHOP, 10).size());
   }

   @Test
   void keepsAFieldWhoseNameHoldsADotAsOneName() {
      DivergenceDecided dotted = decided("201", DivergenceLocation.BODY, List.of("meta.data", "id"),
            DivergenceRule.VALUE_OUTSIDE_TYPE, DivergenceChoice.CONTRACT_OUTDATED, "2026-12-04T10:01:00Z");
      FileDivergenceDecisionJournal journal = new FileDivergenceDecisionJournal(directory);
      keep(PAYMENTS, dotted);

      assertEquals(List.of(dotted), journal.decisions(PAYMENTS, 10));
   }

   @Test
   void skipsTheLinesItCannotReadAndIgnoresAFieldItDoesNotKnow() throws IOException {
      String known = "\"api\":\"Order API\",\"version\":\"1.3\",\"operation\":\"POST /orders\",\"part\":\"201\","
            + "\"location\":\"body\",\"field\":[\"status\"],\"rule\":\"value-outside-enum\",";
      append("{" + known + "\"choice\":\"contract-outdated\",\"decider\":\"ines\","
            + "\"decidedAt\":\"2026-12-04T10:01:00Z\",\"note\":\"later field\"}");
      append("{" + known + "\"choice\":\"merge-anyway\",\"decider\":\"ines\",\"decidedAt\":\"2026-12-04T10:02:00Z\"}");
      append("{" + known.replace("value-outside-enum", "no-such-rule")
            + "\"choice\":\"contract-outdated\",\"decider\":\"ines\",\"decidedAt\":\"2026-12-04T10:02:00Z\"}");
      append("{" + known.replace("\"body\"", "\"cookie\"")
            + "\"choice\":\"contract-outdated\",\"decider\":\"ines\",\"decidedAt\":\"2026-12-04T10:02:00Z\"}");
      append("{" + known.replace("\"operation\":\"POST /orders\",", "")
            + "\"choice\":\"contract-outdated\",\"decider\":\"ines\",\"decidedAt\":\"2026-12-04T10:02:00Z\"}");
      append("{" + known.replace("\"part\":\"201\",", "")
            + "\"choice\":\"contract-outdated\",\"decider\":\"ines\",\"decidedAt\":\"2026-12-04T10:02:00Z\"}");
      append("{\"api\":\"Order API\",\"version\":");

      assertEquals(List.of(status("2026-12-04T10:01:00Z")),
            new FileDivergenceDecisionJournal(directory).decisions(PAYMENTS, 10));
   }

   @Test
   void closesALineTornByACrashBeforeTheNextDecision() throws IOException {
      append("{\"api\":\"Order API\",\"version\":");
      Path file = file();
      Files.writeString(file, Files.readString(file).strip(), StandardCharsets.UTF_8);
      DivergenceDecided status = status("2026-12-04T10:04:00Z");
      FileDivergenceDecisionJournal journal = new FileDivergenceDecisionJournal(directory);
      keep(PAYMENTS, status);
      keep(PAYMENTS, status);

      assertEquals(List.of(status, status), journal.decisions(PAYMENTS, 10));
      assertEquals(3, Files.readAllLines(file).size());
   }

   @Test
   void readsAtMostTheLimitOfALongJournal() {
      FileDivergenceDecisionJournal journal = new FileDivergenceDecisionJournal(directory);
      IntStream.range(0, 30).forEach(index -> keep(PAYMENTS, status("2026-12-04T10:04:00Z")));

      assertEquals(25, journal.decisions(PAYMENTS, 25).size());
   }

   @Test
   void writesNamesOnly() throws IOException {
      keep(PAYMENTS, status("2026-12-04T10:04:00Z"));

      String written = Files.readString(file());
      assertEquals(
            List.of("{\"api\":\"Order API\",\"version\":\"1.3\",\"operation\":\"POST /orders\",\"part\":\"201\","
                  + "\"location\":\"body\",\"field\":[\"status\"],\"rule\":\"value-outside-enum\","
                  + "\"choice\":\"contract-outdated\",\"decider\":\"ines\",\"decidedAt\":\"2026-12-04T10:04:00Z\"}"),
            written.lines().toList());
      assertFalse(written.contains("SHIPPED"));
   }

   // E2.10: the journal appends only what it admits, read under the same lock
   @Test
   void keepsADecisionOnlyWhenWhatItHoldsAdmitsIt() {
      FileDivergenceDecisionJournal journal = new FileDivergenceDecisionJournal(directory);
      DivergenceDecided first = status("2026-12-04T10:01:00Z");
      DivergenceDecided second = status("2026-12-04T10:02:00Z");
      List<List<DivergenceDecided>> seen = new ArrayList<>();

      assertTrue(journal.record(PAYMENTS, first, 10, held -> seen.add(held)));
      assertFalse(journal.record(PAYMENTS, second, 10, held -> seen.add(held) && held.isEmpty()));
      assertTrue(journal.record(PAYMENTS, second, 1, held -> seen.add(held)));

      assertEquals(List.of(List.of(), List.of(first), List.of(first)), seen);
      assertEquals(List.of(first, second), journal.decisions(PAYMENTS, 10));
      assertThrows(IllegalStateException.class, () -> journal.record(PAYMENTS, first, 10, held -> {
         throw new IllegalStateException("full");
      }));
      assertEquals(2, journal.decisions(PAYMENTS, 10).size());
   }

   // Several requests deciding the same at once keep it once (§11 Audit); other
   // replicas are kept out by the file lock the same way
   @Test
   void keepsTheSameDecisionOnceWhenSeveralRequestsAppendAtOnce() throws InterruptedException {
      DivergenceDecided status = status("2026-12-04T10:03:00Z");
      FileDivergenceDecisionJournal journal = new FileDivergenceDecisionJournal(directory);
      List<Thread> requests = IntStream.range(0, 8).mapToObj(index -> Thread.ofPlatform()
            .start(() -> journal.record(PAYMENTS, status, 10, held -> !held.contains(status)))).toList();
      for (Thread request : requests) {
         request.join();
      }

      assertEquals(List.of(status), new FileDivergenceDecisionJournal(directory).decisions(PAYMENTS, 10));
   }

   private void keep(TeamSpaceId teamSpaceId, DivergenceDecided decided) {
      new FileDivergenceDecisionJournal(directory).record(teamSpaceId, decided, 10_000, held -> true);
   }

   private Path file() {
      return directory.resolve("payments-team").resolve("divergence-decisions.jsonl");
   }

   private void append(String line) throws IOException {
      Path file = file();
      Files.createDirectories(file.getParent());
      Files.writeString(file, line + "\n", StandardCharsets.UTF_8, StandardOpenOption.CREATE,
            StandardOpenOption.APPEND);
   }

   private static DivergenceDecided status(String at) {
      return decided("201", DivergenceLocation.BODY, List.of("status"), DivergenceRule.VALUE_OUTSIDE_ENUM,
            DivergenceChoice.CONTRACT_OUTDATED, at);
   }

   private static DivergenceDecided decided(String part, DivergenceLocation location, List<String> names,
         DivergenceRule rule, DivergenceChoice choice, String at) {
      return new DivergenceDecided(
            new DivergenceVerdict(
                  new DivergenceSubject(ApiIdentity.of("Order API", "1.3"),
                        new DivergencePoint(new OperationKey("POST /orders"), new DivergenceKey(
                              new DivergencePlace(part, new DivergenceField(location, new FieldPath(names))), rule))),
                  choice),
            new DivergenceStamp(new Decider("ines"), Instant.parse(at)));
   }
}
