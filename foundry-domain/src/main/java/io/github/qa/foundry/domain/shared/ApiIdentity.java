package io.github.qa.foundry.domain.shared;

/**
 * Which API, in which version: « API Pastry » 2.0. Shared kernel: the contract
 * Test design reads and the proposal it submits name the same API.
 */
public record ApiIdentity(ApiName name, ApiVersion version) {
   public static ApiIdentity of(String name, String version) {
      return new ApiIdentity(new ApiName(name), new ApiVersion(version));
   }

   /** Name and version as people read them: {@code API Pastry 2.0}. */
   public String displayName() {
      return name.value() + " " + version.value();
   }
}
