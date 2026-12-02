package io.github.qa.foundry.application.teamcontext.command;

import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSpaceConfiguredInRepository;
import java.util.Optional;

/**
 * Handles {@link SetUpTeamSpace} (E5.6): records the choices of the first
 * launch in the caller's team folder, the fact {@code TeamSpaceSetUp}, and
 * answers the space as it now stands. A team space configured in its repository
 * is refused with {@link TeamSpaceConfiguredInRepository}; one set up by a
 * first launch may run it again.
 */
public final class SetUpTeamSpaceHandler {
   private final TeamSetups setups;

   public SetUpTeamSpaceHandler(TeamSetups setups) {
      this.setups = setups;
   }

   public SetupOverview handle(SetUpTeamSpace command) {
      setups.state(command.teamSpaceId()).requireSetupAllowed();
      setups.record(command.teamSpaceId(), command.setup());
      return SetupOverview.of(command.teamSpaceId(), SetupState.SET_UP, Optional.of(command.setup()));
   }
}
