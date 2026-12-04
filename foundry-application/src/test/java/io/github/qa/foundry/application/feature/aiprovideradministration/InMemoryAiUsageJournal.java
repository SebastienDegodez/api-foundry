package io.github.qa.foundry.application.feature.aiprovideradministration;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * The AI usage journal of the acceptance tests, in memory (internal gateway,
 * in-memory by policy), one list per team space, each call stamped one minute
 * after the one before from a fixed time. The file journal is proven by
 * FileAiUsageJournalTest and end to end by AiProviderAdministrationIT.
 */
public final class InMemoryAiUsageJournal implements AiUsageJournal {
   static final Instant START = Instant.parse("2026-12-04T09:00:00Z");

   private final Map<TeamSpaceId, List<AiCallEntry>> journals = new LinkedHashMap<>();
   private int kept;

   @Override
   public void record(TeamSpaceId teamSpaceId, AiCalled call) {
      journals.computeIfAbsent(teamSpaceId, space -> new ArrayList<>())
            .add(new AiCallEntry(teamSpaceId, START.plusSeconds(60L * kept++), call));
   }

   @Override
   public List<AiCallEntry> calls(TeamSpaceId teamSpaceId) {
      return List.copyOf(journals.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public List<TeamSpaceId> teamSpaces() {
      return List.copyOf(journals.keySet());
   }
}
