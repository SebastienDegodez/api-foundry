package io.github.qa.foundry.application.feature.teamspace;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.DisabledAlgorithms;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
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
   private final java.util.Map<TeamSpaceId, DisabledAlgorithms> switchedOff = new java.util.HashMap<>();
   private static final PrLanguage FRENCH = new PrLanguage("fr");

   private final Map<TeamSpaceId, TeamConfiguration> configurations = new HashMap<>();
   private final Map<TeamSpaceId, List<DictionaryName>> dictionaries = new HashMap<>();
   private final Map<TeamSpaceId, List<TeamDictionary>> contents = new HashMap<>();

   /** A team space whose configuration holds this seed. */
   public void configure(TeamSpaceId teamSpaceId, String seed) {
      configurations.put(teamSpaceId, new TeamConfiguration(Optional.of(new Seed(seed)), FRENCH));
   }

   /** A team space whose configuration holds this seed and examples mode. */
   public void configure(TeamSpaceId teamSpaceId, String seed, ExamplesMode examples) {
      configurations.put(teamSpaceId, new TeamConfiguration(Optional.of(new Seed(seed)), FRENCH, examples));
   }

   /** A team space whose configuration holds no seed. */
   /** The team space's configuration switches these algorithms off (E1.12). */
   public void switchOff(TeamSpaceId teamSpaceId, String... algorithms) {
      switchedOff.put(teamSpaceId, DisabledAlgorithms.of(List.of(algorithms)));
   }

   @Override
   public DisabledAlgorithms disabledAlgorithms(TeamSpaceId teamSpaceId) {
      return switchedOff.getOrDefault(teamSpaceId, DisabledAlgorithms.none());
   }

   public void configureWithoutSeed(TeamSpaceId teamSpaceId) {
      configurations.put(teamSpaceId, new TeamConfiguration(Optional.empty(), FRENCH));
   }

   public void addDictionary(TeamSpaceId teamSpaceId, String name) {
      dictionaries.computeIfAbsent(teamSpaceId, space -> new ArrayList<>()).add(new DictionaryName(name));
   }

   /** A dictionary of the team space targeting this field with these values. */
   public void addDictionary(TeamSpaceId teamSpaceId, String name, String field, List<String> values) {
      addDictionary(teamSpaceId, name);
      contents.computeIfAbsent(teamSpaceId, space -> new ArrayList<>())
            .add(new TeamDictionary(new DictionaryName(name), field, values));
   }

   /** The team changes one value of a dictionary in its repository. */
   public void replaceDictionaryValue(TeamSpaceId teamSpaceId, String name, String before, String after) {
      contents.get(teamSpaceId)
            .replaceAll(dictionary -> dictionary.name().equals(new DictionaryName(name))
                  ? new TeamDictionary(dictionary.name(), dictionary.field(),
                        dictionary.values().stream().map(value -> value.equals(before) ? after : value).toList())
                  : dictionary);
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      return configurations.getOrDefault(teamSpaceId, new TeamConfiguration(Optional.empty(), FRENCH));
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      return List.copyOf(dictionaries.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId) {
      return List.copyOf(contents.getOrDefault(teamSpaceId, List.of()));
   }
}
