package io.github.qa.foundry.application.feature.contractfromtraffic;

import io.github.qa.foundry.application.design.port.PathDecisionClock;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory path decision journal, its clock, one minute later at each
 * decision, and a team folder without dictionary. The journal file is proven by
 * the foundry-infrastructure tests.
 */
final class KarimDecisions implements PathDecisionJournal, PathDecisionClock, TeamFolder {
   private final Map<TeamSpaceId, List<PathPatternDecided>> journal = new HashMap<>();
   private Instant now = Instant.parse("2026-12-04T10:00:00Z");

   @Override
   public void record(TeamSpaceId teamSpaceId, PathPatternDecided decided) {
      journal.computeIfAbsent(teamSpaceId, none -> new ArrayList<>()).add(decided);
   }

   @Override
   public List<PathPatternDecided> decisions(TeamSpaceId teamSpaceId) {
      return List.copyOf(journal.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public Instant now() {
      now = now.plusSeconds(60);
      return now;
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      throw new UnsupportedOperationException("the consolidation never reads the team configuration");
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      return List.of();
   }

   @Override
   public List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId) {
      return List.of();
   }
}
