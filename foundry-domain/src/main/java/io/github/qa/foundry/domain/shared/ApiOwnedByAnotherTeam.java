package io.github.qa.foundry.domain.shared;

/**
 * Refusal of a change to an API that belongs to another team (API ownership
 * rule, §11 Isolation): correcting its contract, proposing its examples or
 * opening its pull request is its owner's. Names the API and its owner so that
 * the person knows whom to ask.
 */
public final class ApiOwnedByAnotherTeam extends RuntimeException {
   private final transient ApiIdentity api;
   private final transient ApiOwner owner;

   public ApiOwnedByAnotherTeam(ApiIdentity api, ApiOwner owner) {
      super("ApiOwnedByAnotherTeam");
      this.api = api;
      this.owner = owner;
   }

   public ApiIdentity api() {
      return api;
   }

   public ApiOwner owner() {
      return owner;
   }
}
