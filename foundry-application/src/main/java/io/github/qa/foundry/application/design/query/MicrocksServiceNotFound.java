package io.github.qa.foundry.application.design.query;

/**
 * Refusal of a test proposal for an API Microcks does not hold (E2.10): a
 * contract read only in the repository has no Microcks test to run. Names the
 * API.
 */
public final class MicrocksServiceNotFound extends RuntimeException {
   private final String api;

   public MicrocksServiceNotFound(String api) {
      super("MicrocksServiceNotFound");
      this.api = api;
   }

   public String api() {
      return api;
   }
}
