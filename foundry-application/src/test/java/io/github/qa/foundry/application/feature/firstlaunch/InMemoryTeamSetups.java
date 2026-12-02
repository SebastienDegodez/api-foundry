package io.github.qa.foundry.application.feature.firstlaunch;

import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * The team folders of the instance, in memory.
 */
final class InMemoryTeamSetups implements TeamSetups {
   private final Map<TeamSpaceId, TeamSetup> recorded = new HashMap<>();

   @Override
   public SetupState state(TeamSpaceId teamSpaceId) {
      return recorded.containsKey(teamSpaceId) ? SetupState.SET_UP : SetupState.FIRST_LAUNCH;
   }

   @Override
   public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(recorded.get(teamSpaceId));
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
      recorded.put(teamSpaceId, setup);
   }

}
