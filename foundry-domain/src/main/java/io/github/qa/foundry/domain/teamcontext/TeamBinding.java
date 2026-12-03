package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * One administrator's binding (E5.6, §11 Isolation): the repositories of a
 * scope belong to a team space.
 */
public record TeamBinding(TeamSpaceId teamSpace, RepositoryScope scope) {
   /** Whether this binding names this repository. */
   public boolean covers(RepositoryName repository) {
      return scope.covers(repository);
   }

   /** Whether this binding names the repository more narrowly than that one. */
   public boolean narrowerThan(TeamBinding other) {
      return scope.narrowness() > other.scope.narrowness();
   }
}
