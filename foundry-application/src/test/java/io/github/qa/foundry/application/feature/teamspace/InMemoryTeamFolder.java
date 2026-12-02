package io.github.qa.foundry.application.feature.teamspace;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory team folders of the acceptance tests, one per team space, on one
 * instance (internal gateway, in-memory by policy). The real file-system folder
 * is proven by the foundry-infrastructure and foundry-app tests.
 */
public final class InMemoryTeamFolder implements TeamFolder {
   private static final PrLanguage FRENCH = new PrLanguage("fr");

   private final Map<TeamSpaceId, TeamConfiguration> configurations = new HashMap<>();
   private final Map<TeamSpaceId, List<DictionaryName>> dictionaries = new HashMap<>();

   /** A team space whose configuration holds this seed. */
   public void configure(TeamSpaceId teamSpaceId, String seed) {
      configurations.put(teamSpaceId, new TeamConfiguration(Optional.of(new Seed(seed)), FRENCH));
   }

   /** A team space whose configuration holds this seed and examples mode. */
   public void configure(TeamSpaceId teamSpaceId, String seed, ExamplesMode examples) {
      configurations.put(teamSpaceId, new TeamConfiguration(Optional.of(new Seed(seed)), FRENCH, examples));
   }

   /** A team space whose configuration holds no seed. */
   public void configureWithoutSeed(TeamSpaceId teamSpaceId) {
      configurations.put(teamSpaceId, new TeamConfiguration(Optional.empty(), FRENCH));
   }

   public void addDictionary(TeamSpaceId teamSpaceId, String name) {
      dictionaries.computeIfAbsent(teamSpaceId, space -> new ArrayList<>()).add(new DictionaryName(name));
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      return configurations.getOrDefault(teamSpaceId, new TeamConfiguration(Optional.empty(), FRENCH));
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      return List.copyOf(dictionaries.getOrDefault(teamSpaceId, List.of()));
   }
}
