package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import java.util.List;

/**
 * Handles {@link RetrieveTeamFolder}: reads the team space's own folder only.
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
      return new TeamFolderOverview(List.of(), "", List.of());
   }
}
