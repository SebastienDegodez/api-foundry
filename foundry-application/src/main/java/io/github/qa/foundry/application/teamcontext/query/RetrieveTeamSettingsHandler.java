package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import java.util.Optional;

/** Handles {@link RetrieveTeamSettings} from the team space's own folder. */
public final class RetrieveTeamSettingsHandler {
   private final TeamFolder teamFolder;

   public RetrieveTeamSettingsHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public TeamSettings handle(RetrieveTeamSettings query) {
      return new TeamSettings("", Optional.empty(), "");
   }
}
