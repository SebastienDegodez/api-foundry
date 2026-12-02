package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.Optional;

/**
 * The first launch of a team space in its {@code .foundry/} folder (E5.6): its
 * state, the choices it recorded, and recording them.
 */
public interface TeamSetups {
   SetupState state(TeamSpaceId teamSpaceId);

   Optional<TeamSetup> setup(TeamSpaceId teamSpaceId);

   void record(TeamSpaceId teamSpaceId, TeamSetup setup);
}
