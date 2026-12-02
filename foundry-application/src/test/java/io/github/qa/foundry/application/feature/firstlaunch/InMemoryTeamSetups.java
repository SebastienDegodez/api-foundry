package io.github.qa.foundry.application.feature.firstlaunch;

import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * The team folders of the instance, in memory: a team space set up by its first
 * launch allows the repository of its contracts, like the key
 * {@code repositories} the real folder gains.
 */
final class InMemoryTeamSetups implements TeamSetups, TeamRepositories {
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

   @Override
   public AllowedRepositories repositories(TeamSpaceId teamSpaceId) {
      return setup(teamSpaceId).map(setup -> new AllowedRepositories(List.of(setup.contracts().repository())))
            .orElseGet(AllowedRepositories::none);
   }
}
