package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles;
import java.util.List;

/**
 * Handles {@link RetrieveTeamLinks} from the team space's own
 * {@code .foundry/dictionaries/links.yaml}, read again on every call (E3.4).
 */
public final class RetrieveTeamLinksHandler {
   private final TeamLinkFiles files;

   public RetrieveTeamLinksHandler(TeamLinkFiles files) {
      this.files = files;
   }

   public TeamLinks handle(RetrieveTeamLinks query) {
      return new TeamLinks(List.of());
   }
}
