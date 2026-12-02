package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;

/**
 * The repositories a team space may read contracts from and open pull requests
 * into (E1.1, E1.5, §11 Isolation): those its {@code .foundry/config.yaml}
 * names, on their forge. Deny by default: a team space that names none reaches
 * no repository.
 */
public final class AllowedRepositories {
   private final List<RepositoryName> repositories;

   public AllowedRepositories(List<RepositoryName> repositories) {
      this.repositories = List.copyOf(repositories);
   }

   /** No repository at all. */
   public static AllowedRepositories none() {
      return new AllowedRepositories(List.of());
   }

   /** The repositories, in the order the settings name them (E5.3). */
   public List<RepositoryName> names() {
      return repositories;
   }

   /** Whether the team space may reach this repository, on this forge. */
   public boolean allows(RepositoryName repository) {
      return repositories.contains(repository);
   }
}
