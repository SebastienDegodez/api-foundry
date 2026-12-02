package io.github.qa.foundry.application.feature.firstlaunch;

import io.github.qa.foundry.application.teamcontext.port.SetupJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * The instance's administrator settings, in memory: the repositories bound to
 * each team space, and the journal of the first launches.
 */
final class InMemoryTeamBindings implements TeamBindings, SetupJournal {
   private final Map<TeamSpaceId, List<RepositoryScope>> scopes = new HashMap<>();
   private final List<String> journal = new ArrayList<>();

   void bind(TeamSpaceId teamSpaceId, RepositoryScope scope) {
      scopes.computeIfAbsent(teamSpaceId, unbound -> new ArrayList<>()).add(scope);
   }

   List<String> journaled() {
      return List.copyOf(journal);
   }

   @Override
   public BoundRepositories repositoriesOf(TeamSpaceId teamSpaceId) {
      return new BoundRepositories(scopes.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) {
      journal.add(teamSpaceId.value() + " " + author.name() + " " + setup.contracts().repository().value());
   }
}
