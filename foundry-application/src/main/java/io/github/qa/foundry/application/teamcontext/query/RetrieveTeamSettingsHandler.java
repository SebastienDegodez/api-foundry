package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;

/** Handles {@link RetrieveTeamSettings} from the team space's own folder. */
public final class RetrieveTeamSettingsHandler {
   private final TeamFolder teamFolder;

   public RetrieveTeamSettingsHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public TeamSettings handle(RetrieveTeamSettings query) {
      TeamConfiguration configuration = teamFolder.configuration(query.teamSpaceId());
      return new TeamSettings(query.teamSpaceId().value(), configuration.seed().map(Seed::value),
            configuration.pullRequestLanguage().code(), configuration.examples().text());
   }
}
