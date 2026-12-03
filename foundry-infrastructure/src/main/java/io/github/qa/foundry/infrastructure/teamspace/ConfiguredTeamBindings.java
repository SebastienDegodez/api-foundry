package io.github.qa.foundry.infrastructure.teamspace;

import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The repositories an administrator bound to each team space (E5.6, §11
 * Isolation), from two instance settings, one per forge: GitHub
 * ({@code foundry.github.team-bindings}), a list of
 * {@code <team space>=<owner>/*} or {@code <team space>=<owner>/<repository>}
 * entries, {@code payments-team=payments/*,claims-team=claims/claims-api};
 * Azure DevOps ({@code foundry.azure-devops.team-bindings}), a list of
 * {@code <team space>=<organization>/*},
 * {@code <team space>=<organization>/<project>/*} or
 * {@code <team space>=<organization>/<project>/<repository>} entries,
 * {@code claims-team=contoso/Claims/*}. A malformed entry (no team space, no
 * git names, or as many segments as its forge does not name a repository by)
 * stops the start, naming its setting; a team space without entry is bound to
 * nothing.
 */
public final class ConfiguredTeamBindings implements TeamBindings, InstanceBindings {
   private final List<TeamBinding> entries;
   private final Map<TeamSpaceId, BoundRepositories> bindings;

   /** GitHub bindings only. */
   public ConfiguredTeamBindings(List<String> gitHub) {
      this(gitHub, List.of());
   }

   public ConfiguredTeamBindings(List<String> gitHub, List<String> azureDevOps) {
      this.entries = Stream.concat(bindings(gitHub, Forge.GITHUB), bindings(azureDevOps, Forge.AZURE_DEVOPS)).toList();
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

   private static Stream<TeamBinding> bindings(List<String> entries, Forge forge) {
      return entries.stream().map(String::trim).filter(entry -> !entry.isEmpty()).map(entry -> binding(entry, forge));
   }

   private static TeamBinding binding(String entry, Forge forge) {
      int equals = entry.indexOf('=');
      if (equals <= 0) {
         throw malformed(entry, forge, null);
      }
      try {
         return new TeamBinding(new TeamSpaceId(entry.substring(0, equals).trim()),
               new RepositoryScope(forge, entry.substring(equals + 1).trim()));
      } catch (RepositoryLocationInvalid invalid) {
         throw malformed(entry, forge, invalid);
      }
   }

   /** A malformed entry, naming its setting and the forms it takes. */
   private static IllegalArgumentException malformed(String entry, Forge forge, RuntimeException cause) {
      return new IllegalArgumentException(forge == Forge.GITHUB
            ? "foundry.github.team-bindings: each entry is <team space>=<owner>/* or <owner>/<repository>: " + entry
            : "foundry.azure-devops.team-bindings: each entry is <team space>=<organization>/*, "
                  + "<organization>/<project>/* or <organization>/<project>/<repository>: " + entry,
            cause);
   }
}
