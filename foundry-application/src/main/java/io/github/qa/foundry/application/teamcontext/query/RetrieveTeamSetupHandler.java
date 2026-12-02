package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamSetups;

/**
 * Handles {@link RetrieveTeamSetup} (E5.6): reads only the caller's team folder
 * (§11 Isolation).
 */
public final class RetrieveTeamSetupHandler {
   private final TeamSetups setups;

   public RetrieveTeamSetupHandler(TeamSetups setups) {
      this.setups = setups;
   }

   public SetupOverview handle(RetrieveTeamSetup query) {
      return SetupOverview.of(query.teamSpaceId(), setups.state(query.teamSpaceId()),
            setups.setup(query.teamSpaceId()));
   }
}
