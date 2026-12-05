package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;

/** Handles {@link RetrieveSpaceSettings}. */
public final class RetrieveSpaceSettingsHandler {
   private final TeamFolderFiles files;

   public RetrieveSpaceSettingsHandler(TeamFolderFiles files) {
      this.files = files;
   }

   public SpaceSettings handle(RetrieveSpaceSettings query) {
      throw new UnsupportedOperationException("not yet: " + files);
   }
}
