package io.github.qa.foundry.application.design.query;

import static org.junit.jupiter.api.Assertions.assertEquals;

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
import java.util.Map;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The usage the administrator reads (§11 Audit, story #57 AC-03): the journals
 * of every team space, only the calls since the period's start, counted by
 * provider and the latest listed newest first, at most fifty.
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
   void listsAtMostFiftyCallsButCountsThemAll() {
      IntStream.range(0, 60).forEach(minute -> journal.keep(PAYMENTS, SINCE.plusSeconds(60L * minute), OPENAI));

      AiUsage usage = new ListAiUsageHandler(journal).handle(new ListAiUsage(SINCE));

      assertEquals(50, usage.latest().size());
      assertEquals(SINCE.plusSeconds(60L * 59), usage.latest().get(0).at());
      assertEquals(List.of(new ProviderCalls(OPENAI, 60)), usage.providers());
   }

   /** A journal holding the calls the test keeps, per team space. */
   private static final class Journal implements AiUsageJournal {
      private final Map<TeamSpaceId, List<AiCallEntry>> calls = new LinkedHashMap<>();

      void keep(TeamSpaceId teamSpaceId, Instant at, AiProvider provider) {
         calls.computeIfAbsent(teamSpaceId, space -> new ArrayList<>())
               .add(new AiCallEntry(teamSpaceId, at, new AiCalled(provider, "model", "gap-filling",
                     "POST /pastry request.body.price (price)", new AiScore(1, 1))));
      }

      @Override
      public void record(TeamSpaceId teamSpaceId, AiCalled call) {
         throw new UnsupportedOperationException("read only");
      }

      @Override
      public List<AiCallEntry> calls(TeamSpaceId teamSpaceId) {
         return calls.getOrDefault(teamSpaceId, List.of());
      }

      @Override
      public List<TeamSpaceId> teamSpaces() {
         return List.copyOf(calls.keySet());
      }
   }
}
