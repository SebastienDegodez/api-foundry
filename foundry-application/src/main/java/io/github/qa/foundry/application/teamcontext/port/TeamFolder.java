package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.List;

/**
 * Reads the {@code .foundry/} folder of one team space: its configuration and
 * the names of its dictionaries and their content (PRD §10).
 */
public interface TeamFolder {
   TeamConfiguration configuration(TeamSpaceId teamSpaceId);

   List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId);

   /** The dictionaries of the team space, in file-name order. */
   List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId);
}
