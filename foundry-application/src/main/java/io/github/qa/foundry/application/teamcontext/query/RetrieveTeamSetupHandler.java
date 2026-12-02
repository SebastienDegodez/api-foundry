package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamSetups;

/** Handles {@link RetrieveTeamSetup} (E5.6). */
public final class RetrieveTeamSetupHandler {
   private final TeamSetups setups;

   public RetrieveTeamSetupHandler(TeamSetups setups) {
      this.setups = setups;
   }

   public SetupOverview handle(RetrieveTeamSetup query) {
      return new SetupOverview(null, false, null, null, null, null, false, false, null);
   }
}
