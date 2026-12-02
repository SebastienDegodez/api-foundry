package io.github.qa.foundry.application.teamcontext.command;

import io.github.qa.foundry.application.teamcontext.port.SetupJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;
import io.github.qa.foundry.domain.shared.RepositoryNotReached;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.teamcontext.TeamSpaceConfiguredInRepository;
import java.util.Optional;

/**
 * Handles {@link SetUpTeamSpace} (E5.6): records the choices of the first
 * launch in the caller's team folder, the fact {@code TeamSpaceSetUp}, after
 * journaling who ran it (§11 Audit): a run is never written without its line,
 * and a journal that cannot be written stops the run. It answers the space as
 * it now stands. Refused with {@link TeamSpaceConfiguredInRepository} for a
 * team space configured in its repository, and with
 * {@link RepositoryNotReached} for a repository outside those an administrator
 * bound to the team space (§11 Isolation); nothing is recorded then. A team
 * space set up by a first launch may run it again.
 */
public final class SetUpTeamSpaceHandler {
   private final TeamSetups setups;
   private final TeamBindings bindings;
   private final SetupJournal journal;

   public SetUpTeamSpaceHandler(TeamSetups setups, TeamBindings bindings, SetupJournal journal) {
      this.setups = setups;
      this.bindings = bindings;
      this.journal = journal;
   }

   public SetupOverview handle(SetUpTeamSpace command) {
      TeamSetup setup = command.setup();
      setups.state(command.teamSpaceId()).requireSetupAllowed();
      bindings.repositoriesOf(command.teamSpaceId()).requireCovers(setup.contracts().repository());
      journal.record(command.teamSpaceId(), command.author(), setup);
      setups.record(command.teamSpaceId(), setup);
      return SetupOverview.of(command.teamSpaceId(), SetupState.SET_UP, Optional.of(setup));
   }
}
