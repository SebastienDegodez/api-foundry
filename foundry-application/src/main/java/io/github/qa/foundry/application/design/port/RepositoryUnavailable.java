package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.Forge;

/**
 * Refusal: the forge holding the repository does not answer, answers an error,
 * or none is configured. Carries that forge. The other contract sources stay
 * usable.
 */
public final class RepositoryUnavailable extends RuntimeException {
   private final transient Forge forge;

   public RepositoryUnavailable(Forge forge) {
      super("RepositoryUnavailable");
      this.forge = forge;
   }

   public RepositoryUnavailable(Forge forge, Throwable cause) {
      super("RepositoryUnavailable", cause);
      this.forge = forge;
   }

   public Forge forge() {
      return forge;
   }
}
