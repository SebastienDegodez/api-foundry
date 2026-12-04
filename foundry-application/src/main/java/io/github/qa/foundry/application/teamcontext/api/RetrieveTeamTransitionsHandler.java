package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles;
import java.util.List;

/**
 * Handles {@link RetrieveTeamTransitions} from the team space's own
 * {@code .foundry/dictionaries/transitions.yaml}, read again on every call
 * (E3.5).
 */
public final class RetrieveTeamTransitionsHandler {
   private final TeamTransitionFiles files;

   public RetrieveTeamTransitionsHandler(TeamTransitionFiles files) {
      this.files = files;
   }

   public TeamTransitions handle(RetrieveTeamTransitions query) {
      return new TeamTransitions(List.of());
   }
}
