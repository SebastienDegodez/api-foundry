package io.github.qa.foundry.application.design.query;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.HashSet;
import java.util.Map;
import java.util.Set;
import java.util.function.Consumer;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The usage the administrator reads (§11 Audit, story #57 AC-03): the journals
 * of every team space, only the calls since the period's start, counted by
 * provider and the latest listed newest first, at most fifty, whatever the
 * journals hold; a journal that cannot be read is named, the others still read.
 */
class ListAiUsageHandlerTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final AiProvider COPILOT = new AiProvider("copilot-cli");
   private static final AiProvider OPENAI = new AiProvider("openai");
   private static final Instant SINCE = Instant.parse("2026-11-04T09:00:00Z");

   private final Journal journal = new Journal();

   @Test
   void countsTheCallsOfEverySpaceSinceTheStartByProviderAndListsTheLatestFirst() {
      journal.keep(PAYMENTS, SINCE.minusSeconds(1), OPENAI);
      journal.keep(PAYMENTS, SINCE, OPENAI);
      journal.keep(CLAIMS, SINCE.plusSeconds(60), COPILOT);
      journal.keep(PAYMENTS, SINCE.plusSeconds(120), OPENAI);

      AiUsage usage = new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertEquals(List.of(new ProviderCalls(OPENAI, 2), new ProviderCalls(COPILOT, 1)), usage.providers());
      assertEquals(List.of(SINCE.plusSeconds(120), SINCE.plusSeconds(60), SINCE),
            usage.latest().stream().map(AiCallEntry::at).toList());
      assertEquals(List.of(PAYMENTS, CLAIMS, PAYMENTS), usage.latest().stream().map(AiCallEntry::teamSpaceId).toList());
   }

   @Test
   void providersFirstCalledAtOnceAreListedByName() {
      journal.keep(PAYMENTS, SINCE, OPENAI);
      journal.keep(CLAIMS, SINCE, COPILOT);

      AiUsage usage = new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertEquals(List.of(new ProviderCalls(COPILOT, 1), new ProviderCalls(OPENAI, 1)), usage.providers());
   }

   @Test
   void listsAtMostFiftyCallsButCountsThemAll() {
      IntStream.range(0, 60).forEach(minute -> journal.keep(PAYMENTS, SINCE.plusSeconds(60L * minute), OPENAI));

      AiUsage usage = new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertEquals(50, usage.latest().size());
      assertEquals(SINCE.plusSeconds(60L * 59), usage.latest().get(0).at());
      assertEquals(List.of(new ProviderCalls(OPENAI, 60)), usage.providers());
   }

   @Test
   void readsEveryCallOfAHugeJournalButHoldsOnlyTheLatestFiftyAndTheCounts() {
      AiUsage usage = new ListAiUsageHandler(new Endless(200_000)).handle(new ListAiUsage(SINCE));

      assertEquals(List.of(new ProviderCalls(OPENAI, 100_000), new ProviderCalls(COPILOT, 100_000)), usage.providers());
      assertEquals(ListAiUsageHandler.LATEST, usage.latest().size());
      assertEquals(SINCE.plusSeconds(199_999), usage.latest().get(0).at());
      assertEquals(SINCE.plusSeconds(199_950), usage.latest().get(49).at());
   }

   @Test
   void asksEachJournalOnlyForTheCallsSinceTheStart() {
      journal.keep(PAYMENTS, SINCE.minusSeconds(1), OPENAI);

      new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertEquals(List.of(SINCE), journal.asked);
   }

   @Test
   void countsNoCallOfAJournalReadOnlyInPart() {
      journal.keep(PAYMENTS, SINCE, OPENAI);
      journal.keep(CLAIMS, SINCE.plusSeconds(60), COPILOT);
      journal.unreadable.add(CLAIMS);

      AiUsage usage = new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertEquals(List.of(PAYMENTS), usage.latest().stream().map(AiCallEntry::teamSpaceId).toList());
      assertEquals(List.of(new ProviderCalls(OPENAI, 1)), usage.providers());
   }

   @Test
   void journalsThatCannotBeListedGiveNoUsageAndSaySoRatherThanFail() {
      journal.keep(PAYMENTS, SINCE, OPENAI);
      journal.unlisted = true;

      AiUsage usage = new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertFalse(usage.listed());
      assertEquals(List.of(), usage.providers());
      assertEquals(List.of(), usage.latest());
      assertTrue(new ListAiUsageHandler(new Journal()).handle(new ListAiUsage(SINCE)).listed());
   }

   @Test
   void namesAJournalThatCannotBeReadAndStillReadsTheOthers() {
      journal.keep(PAYMENTS, SINCE, OPENAI);
      journal.keep(CLAIMS, SINCE.plusSeconds(60), COPILOT);
      journal.unreadable.add(CLAIMS);

      AiUsage usage = new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertEquals(List.of(CLAIMS), usage.unreadable());
      assertEquals(List.of(new ProviderCalls(OPENAI, 1)), usage.providers());
      assertEquals(List.of(), new ListAiUsageHandler(new Journal()).handle(new ListAiUsage(SINCE)).unreadable());
   }

   private static AiCallEntry entry(TeamSpaceId teamSpaceId, Instant at, AiProvider provider) {
      return new AiCallEntry(teamSpaceId, at, new AiCalled(provider, "model", "gap-filling",
            "POST /pastry request.body.price (price)", new AiScore(1, 1)));
   }

   /**
    * One team space whose journal gives this many calls, one second apart,
    * alternating providers, made one at a time and held nowhere.
    */
   private record Endless(int calls) implements AiUsageJournal {
      @Override
      public boolean record(TeamSpaceId teamSpaceId, AiCalled call) {
         throw new UnsupportedOperationException("read only");
      }

      @Override
      public boolean read(TeamSpaceId teamSpaceId, Instant since, Consumer<AiCallEntry> reader) {
         IntStream.range(0, calls).forEach(second -> reader
               .accept(entry(teamSpaceId, SINCE.plusSeconds(second), second % 2 == 0 ? OPENAI : COPILOT)));
         return true;
      }

      @Override
      public List<TeamSpaceId> teamSpaces() {
         return List.of(PAYMENTS);
      }
   }

   /** A journal holding the calls the test keeps, per team space. */
   private static final class Journal implements AiUsageJournal {
      private final Map<TeamSpaceId, List<AiCallEntry>> calls = new LinkedHashMap<>();
      private final List<Instant> asked = new ArrayList<>();
      private final Set<TeamSpaceId> unreadable = new HashSet<>();
      private boolean unlisted;

      void keep(TeamSpaceId teamSpaceId, Instant at, AiProvider provider) {
         calls.computeIfAbsent(teamSpaceId, space -> new ArrayList<>()).add(entry(teamSpaceId, at, provider));
      }

      @Override
      public boolean record(TeamSpaceId teamSpaceId, AiCalled call) {
         throw new UnsupportedOperationException("read only");
      }

      @Override
      public boolean read(TeamSpaceId teamSpaceId, Instant since, Consumer<AiCallEntry> reader) {
         asked.add(since);
         calls.getOrDefault(teamSpaceId, List.of()).stream().filter(entry -> !entry.at().isBefore(since))
               .forEach(reader);
         return !unreadable.contains(teamSpaceId);
      }

      @Override
      public List<TeamSpaceId> teamSpaces() {
         if (unlisted) {
            throw new IllegalStateException("the journals cannot be listed");
         }
         return List.copyOf(calls.keySet());
      }
   }
}
