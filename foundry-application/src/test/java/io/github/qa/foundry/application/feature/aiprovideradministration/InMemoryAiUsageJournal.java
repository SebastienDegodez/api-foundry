package io.github.qa.foundry.application.feature.aiprovideradministration;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.function.Consumer;

/**
 * The AI usage journal of the acceptance tests, in memory (internal gateway,
 * in-memory by policy), one list per team space, each call stamped one minute
 * after the one before from a fixed time; a team space's journal can be made to
 * keep nothing, as a full disk would. The file journal is proven by
 * FileAiUsageJournalTest and end to end by AiProviderAdministrationIT.
 */
public final class InMemoryAiUsageJournal implements AiUsageJournal {
   static final Instant START = Instant.parse("2026-12-04T09:00:00Z");

   private final Map<TeamSpaceId, List<AiCallEntry>> journals = new LinkedHashMap<>();
   private final Set<TeamSpaceId> refusing = new HashSet<>();
   private int kept;

   /** From now on, this team space's journal keeps nothing. */
   void refuses(TeamSpaceId teamSpaceId) {
      refusing.add(teamSpaceId);
   }

   @Override
   public boolean record(TeamSpaceId teamSpaceId, AiCalled call) {
      if (refusing.contains(teamSpaceId)) {
         return false;
      }
      journals.computeIfAbsent(teamSpaceId, space -> new ArrayList<>())
            .add(new AiCallEntry(teamSpaceId, START.plusSeconds(60L * kept++), call));
      return true;
   }

   @Override
   public boolean read(TeamSpaceId teamSpaceId, Instant since, Consumer<AiCallEntry> reader) {
      calls(teamSpaceId).stream().filter(entry -> !entry.at().isBefore(since)).forEach(reader);
      return true;
   }

   /** Every call the team space's journal keeps, oldest first. */
   public List<AiCallEntry> calls(TeamSpaceId teamSpaceId) {
      return List.copyOf(journals.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public List<TeamSpaceId> teamSpaces() {
      return List.copyOf(journals.keySet());
   }
}
