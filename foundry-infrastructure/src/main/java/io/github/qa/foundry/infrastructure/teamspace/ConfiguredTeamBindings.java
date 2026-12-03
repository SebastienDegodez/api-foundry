package io.github.qa.foundry.infrastructure.teamspace;

import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;

/**
 * The GitHub repositories an administrator bound to each team space, from the
 * instance setting {@code foundry.github.team-bindings} (E5.6, §11 Isolation):
 * a list of {@code <team space>=<owner>/*} or
 * {@code <team space>=<owner>/<repository>} entries,
 * {@code payments-team=payments/*,claims-team=claims/claims-api}. A malformed
 * entry stops the start; a team space without entry is bound to nothing.
 */
public final class ConfiguredTeamBindings implements TeamBindings, InstanceBindings {
   private final List<TeamBinding> entries;
   private final Map<TeamSpaceId, BoundRepositories> bindings;

   public ConfiguredTeamBindings(List<String> gitHub, List<String> azureDevOps) {
      this(gitHub);
   }

   public ConfiguredTeamBindings(List<String> entries) {
      this.entries = entries.stream().map(String::trim).filter(entry -> !entry.isEmpty())
            .map(ConfiguredTeamBindings::binding).toList();
      this.bindings = this.entries.stream().collect(Collectors.groupingBy(TeamBinding::teamSpace, Collectors
            .collectingAndThen(Collectors.mapping(TeamBinding::scope, Collectors.toList()), BoundRepositories::new)));
   }

   @Override
   public BoundRepositories repositoriesOf(TeamSpaceId teamSpaceId) {
      return bindings.getOrDefault(teamSpaceId, BoundRepositories.none());
   }

   /**
    * The owner of each repository: the team the narrowest binding names (API
    * ownership rule).
    */
   @Override
   public RepositoryOwners owners() {
      return new RepositoryOwners(entries);
   }

   private static TeamBinding binding(String entry) {
      int equals = entry.indexOf('=');
      if (equals <= 0) {
         throw new IllegalArgumentException(
               "foundry.github.team-bindings: each entry is <team space>=<owner>/* or <owner>/<repository>: " + entry);
      }
      return new TeamBinding(new TeamSpaceId(entry.substring(0, equals).trim()),
            new RepositoryScope(Forge.GITHUB, entry.substring(equals + 1).trim()));
   }
}
