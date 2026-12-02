package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;

/** Handles {@link ListDictionaries}: reads the team space's own folder only. */
public final class ListDictionariesHandler {
   private final TeamFolder teamFolder;

   public ListDictionariesHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public DictionaryList handle(ListDictionaries query) {
      return new DictionaryList(
            teamFolder.dictionaries(query.teamSpaceId()).stream().map(DictionaryName::value).toList());
   }
}
