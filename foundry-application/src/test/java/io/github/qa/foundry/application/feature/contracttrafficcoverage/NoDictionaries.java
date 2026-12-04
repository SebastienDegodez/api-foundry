package io.github.qa.foundry.application.feature.contracttrafficcoverage;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.List;

/**
 * A team folder without dictionary: the path patterns are named after the
 * contracts and the segment before each value. The team folder is proven by the
 * foundry-infrastructure tests.
 */
public final class NoDictionaries implements TeamFolder {
   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      throw new UnsupportedOperationException("the coverage never reads the team configuration");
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
