package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Published query: a file of a team space's folder revised by an edit, a
 * dictionary or the confidence threshold (E5.3). It writes nothing.
 */
public final class ReviseTeamFolder {
   private final TeamFolderFiles files;

   public ReviseTeamFolder(TeamFolderFiles files) {
      this.files = files;
   }

   /** The dictionary of the team space with this edited text. */
   public TeamFolderRevision dictionary(TeamSpaceId teamSpaceId, String dictionary, String text) {
      return new TeamFolderRevision("", "", "");
   }

   /** The configuration of the team space with this confidence threshold. */
   public TeamFolderRevision confidenceThreshold(TeamSpaceId teamSpaceId, String threshold) {
      return new TeamFolderRevision("", "", "");
   }
}
