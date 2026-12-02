package io.github.qa.foundry.domain.shared;

/**
 * Refusal of a repository a team space cannot reach (E5.6, §11 Isolation): one
 * outside the repositories an administrator bound to the team space, or one
 * Foundry's identity on its forge does not reach. Both answer the same, so the
 * answer never tells whether another team's repository exists.
 */
public final class RepositoryNotReached extends RuntimeException {
   private final transient RepositoryName repository;

   public RepositoryNotReached(RepositoryName repository) {
      super("RepositoryNotReached");
      this.repository = repository;
   }

   public RepositoryName repository() {
      return repository;
   }
}
