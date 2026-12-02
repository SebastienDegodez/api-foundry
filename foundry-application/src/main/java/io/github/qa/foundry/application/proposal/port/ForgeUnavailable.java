package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.Forge;

/**
 * Refusal: the forge a pull request is opened on does not answer, answers an
 * error, or none is configured. Carries that forge.
 */
public final class ForgeUnavailable extends RuntimeException {
   private final transient Forge forge;

   public ForgeUnavailable(Forge forge) {
      super("ForgeUnavailable");
      this.forge = forge;
   }

   public ForgeUnavailable(Forge forge, Throwable cause) {
      super("ForgeUnavailable", cause);
      this.forge = forge;
   }

   public Forge forge() {
      return forge;
   }
}
