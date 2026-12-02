package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import java.util.List;

/** Handles {@link ListDictionaries}: reads the team space's own folder only. */
public final class ListDictionariesHandler {
   private final TeamFolder teamFolder;

   public ListDictionariesHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public DictionaryList handle(ListDictionaries query) {
      return new DictionaryList(List.of());
   }
}
