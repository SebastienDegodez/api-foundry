package io.github.qa.foundry.application.feature.pathpatterns;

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
 * In-memory doubles of the path decision journal, its clock, one minute later
 * at each decision, and the team folder's dictionaries. The journal file is
 * proven by the foundry-infrastructure tests.
 */
final class InMemoryPathDecisions implements PathDecisionJournal, PathDecisionClock, TeamFolder {
   private final Map<TeamSpaceId, List<PathPatternDecided>> journal = new HashMap<>();
   private final Map<TeamSpaceId, List<TeamDictionary>> dictionaries = new HashMap<>();
   private Instant now = Instant.parse("2026-12-03T15:00:00Z");

   void addDictionary(TeamSpaceId teamSpaceId, TeamDictionary dictionary) {
      dictionaries.computeIfAbsent(teamSpaceId, none -> new ArrayList<>()).add(dictionary);
   }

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
      throw new UnsupportedOperationException("path patterns never read the team configuration");
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      return readDictionaries(teamSpaceId).stream().map(TeamDictionary::name).toList();
   }

   @Override
   public List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId) {
      return List.copyOf(dictionaries.getOrDefault(teamSpaceId, List.of()));
   }
}
