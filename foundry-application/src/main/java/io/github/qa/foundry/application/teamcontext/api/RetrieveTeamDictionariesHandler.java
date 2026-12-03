package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import java.util.List;

/**
 * Handles {@link RetrieveTeamDictionaries} from the team space's own folder:
 * its dictionaries in file-name order, read again on every call (E1.1, E2.8);
 * refused with {@code DictionaryNotReadable} when one cannot be read.
 */
public final class RetrieveTeamDictionariesHandler {
   private final TeamFolder teamFolder;

   public RetrieveTeamDictionariesHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public List<DictionaryValues> handle(RetrieveTeamDictionaries query) {
      return teamFolder.readDictionaries(query.teamSpaceId()).stream()
            .map(dictionary -> new DictionaryValues(dictionary.name().value(), dictionary.field(), dictionary.values()))
            .toList();
   }
}
