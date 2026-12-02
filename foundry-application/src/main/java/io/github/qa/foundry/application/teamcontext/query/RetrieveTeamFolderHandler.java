package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview.AllowedRepository;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview.EditableDictionary;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;

/**
 * Handles {@link RetrieveTeamFolder}: reads the team space's own folder only
 * (§11 Isolation) and writes nothing. A dictionary a generation cannot read is
 * still listed, with no field and no value, so that it can be fixed (E5.3).
 */
public final class RetrieveTeamFolderHandler {
   private final TeamFolder teamFolder;
   private final TeamFolderFiles files;
   private final TeamRepositories repositories;

   public RetrieveTeamFolderHandler(TeamFolder teamFolder, TeamFolderFiles files, TeamRepositories repositories) {
      this.teamFolder = teamFolder;
      this.files = files;
      this.repositories = repositories;
   }

   public TeamFolderOverview handle(RetrieveTeamFolder query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      return new TeamFolderOverview(
            teamFolder.dictionaries(teamSpaceId).stream().map(name -> editable(teamSpaceId, name)).toList(),
            new ConfigurationText(files.configurationText(teamSpaceId)).threshold().text(),
            repositories.repositories(teamSpaceId).names().stream()
                  .map(name -> new AllowedRepository(name.forge().identifier(), name.value())).toList());
   }

   private EditableDictionary editable(TeamSpaceId teamSpaceId, DictionaryName name) {
      String text = text(teamSpaceId, name);
      try {
         TeamDictionary dictionary = files.readDictionary(name, text);
         return new EditableDictionary(name.value(), dictionary.field(), dictionary.values().size(), text);
      } catch (DictionaryNotReadable unreadable) {
         return new EditableDictionary(name.value(), "", 0, text);
      }
   }

   private String text(TeamSpaceId teamSpaceId, DictionaryName name) {
      try {
         return files.dictionaryText(teamSpaceId, name).orElse("");
      } catch (DictionaryNotReadable unreadable) {
         return "";
      }
   }
}
