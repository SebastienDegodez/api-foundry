package io.github.qa.foundry.application.design.port;

/**
 * Refusal: Microcks does not answer, so its imported APIs cannot be read
 * (E1.1). The other contract sources do not depend on it (§11 Innocuité). The
 * core returns the reason; the entry point picks the message.
 */
public final class MicrocksUnavailable extends RuntimeException {
   public MicrocksUnavailable(Throwable cause) {
      super("MicrocksUnavailable", cause);
   }

   public MicrocksUnavailable() {
      super("MicrocksUnavailable");
   }
}
