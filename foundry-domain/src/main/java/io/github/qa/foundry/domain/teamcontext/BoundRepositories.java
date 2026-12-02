package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.RepositoryNotReached;
import java.util.List;

/**
 * The repositories an administrator bound to a team space (E5.6, §11
 * Isolation), the only ones its first launch may count contracts in or choose.
 * Deny by default: a team space bound to none reaches none.
 */
public final class BoundRepositories {
   private final List<RepositoryScope> scopes;

   public BoundRepositories(List<RepositoryScope> scopes) {
      this.scopes = List.copyOf(scopes);
   }

   /** No repository at all. */
   public static BoundRepositories none() {
      return new BoundRepositories(List.of());
   }

   /** Whether one of the scopes covers this repository. */
   public boolean covers(RepositoryName repository) {
      return scopes.stream().anyMatch(scope -> scope.covers(repository));
   }

   /** Refuses, with {@link RepositoryNotReached}, a repository no scope covers. */
   public void requireCovers(RepositoryName repository) {
      if (!covers(repository)) {
         throw new RepositoryNotReached(repository);
      }
   }
}
