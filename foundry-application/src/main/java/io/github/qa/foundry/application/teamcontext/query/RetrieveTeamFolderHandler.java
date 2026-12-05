package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview.AllowedRepository;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview.EditableDictionary;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThresholdInvalid;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.List;

/**
 * Handles {@link RetrieveTeamFolder}: reads the team space's own folder only
 * (§11 Isolation) and writes nothing. A dictionary a generation cannot read is
 * still listed, with no field and no value, and a threshold that is not one is
 * given as written, so that both can be fixed (E5.3). The repositories listed
 * are those the team space reaches: named in its settings and bound to it by an
 * administrator ({@link RepositoryAccess}).
 */
public final class RetrieveTeamFolderHandler {
   private final TeamFolder teamFolder;
   private final TeamFolderFiles files;
   private final TeamRepositories repositories;
   private final RepositoryAccess access;

   public RetrieveTeamFolderHandler(TeamFolder teamFolder, TeamFolderFiles files, TeamRepositories repositories,
         RepositoryAccess access) {
      this.teamFolder = teamFolder;
      this.files = files;
      this.repositories = repositories;
      this.access = access;
   }

   public TeamFolderOverview handle(RetrieveTeamFolder query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      List<EditableDictionary> dictionaries = teamFolder.dictionaries(teamSpaceId).stream()
            .map(name -> editable(teamSpaceId, name)).toList();
      List<AllowedRepository> allowed = repositories.repositories(teamSpaceId).names().stream()
            .filter(name -> access.allows(teamSpaceId, name))
            .map(name -> new AllowedRepository(name.forge().identifier(), name.value())).toList();
      ConfigurationText configuration = new ConfigurationText(files.configurationText(teamSpaceId).orElse(""));
      try {
         return new TeamFolderOverview(dictionaries, configuration.threshold().text(), true, allowed);
      } catch (ConfidenceThresholdInvalid invalid) {
         return new TeamFolderOverview(dictionaries, invalid.text(), false, allowed);
      }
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
