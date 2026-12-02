package io.github.qa.foundry.application.proposal.port;

/**
 * Refusal: the forge a pull request is opened on (GitHub) does not answer,
 * answers an error, or none is configured.
 */
public final class ForgeUnavailable extends RuntimeException {
   public ForgeUnavailable() {
      super("ForgeUnavailable");
   }

   public ForgeUnavailable(Throwable cause) {
      super("ForgeUnavailable", cause);
   }
}
