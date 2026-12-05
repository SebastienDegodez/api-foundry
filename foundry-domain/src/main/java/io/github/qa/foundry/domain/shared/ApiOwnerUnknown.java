package io.github.qa.foundry.domain.shared;

/**
 * Refusal of a change to an API whose owner Foundry cannot tell (API ownership
 * rule, §11 Isolation): an importer of a repository bound to a team may import
 * it, but its last import failed and Microcks no longer says which APIs it
 * imports. Correcting its contract, proposing its examples or opening its pull
 * request waits until that importer imports again; reading it does not. Names
 * the API.
 */
public final class ApiOwnerUnknown extends RuntimeException {
   private final transient ApiIdentity api;

   public ApiOwnerUnknown(ApiIdentity api) {
      super("ApiOwnerUnknown");
      this.api = api;
   }

   public ApiIdentity api() {
      return api;
   }
}
