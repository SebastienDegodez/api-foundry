package io.github.qa.foundry.application.teamcontext.command;

import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;

/** Handles {@link SetUpTeamSpace} (E5.6). */
public final class SetUpTeamSpaceHandler {
   private final TeamSetups setups;

   public SetUpTeamSpaceHandler(TeamSetups setups) {
      this.setups = setups;
   }

   public SetupOverview handle(SetUpTeamSpace command) {
      return new SetupOverview(null, false, null, null, null, null, false, false, null);
   }
}
