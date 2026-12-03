package io.github.qa.foundry.domain.shared;

/**
 * Refusal of a change to a repository that belongs to another team (API
 * ownership rule, §11 Isolation): proposing examples of a contract it holds, or
 * opening a pull request onto it, is the team's an administrator bound it to,
 * whatever the settings of the team asking list. Names the repository and its
 * owner so that the person knows whom to ask.
 */
public final class RepositoryOwnedByAnotherTeam extends RuntimeException {
   private final transient RepositoryName repository;
   private final transient ApiOwner owner;

   public RepositoryOwnedByAnotherTeam(RepositoryName repository, ApiOwner owner) {
      super("RepositoryOwnedByAnotherTeam");
      this.repository = repository;
      this.owner = owner;
   }

   public RepositoryName repository() {
      return repository;
   }

   public ApiOwner owner() {
      return owner;
   }
}
