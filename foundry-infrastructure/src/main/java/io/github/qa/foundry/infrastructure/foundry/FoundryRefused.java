package io.github.qa.foundry.infrastructure.foundry;

/**
 * The Foundry instance refused an exchange: its HTTP status, the reason of the
 * core ({@code ProposalAlreadyApproved}, {@code CorrectedValueNotTraced}) when
 * it gave one, and its message, already in the person's language.
 */
public final class FoundryRefused extends RuntimeException {
   private final int status;
   private final String reason;

   FoundryRefused(int status, String reason, String message) {
      super(message);
      this.status = status;
      this.reason = reason;
   }

   /** The HTTP status of the refusal (400, 401, 403, 404, 409, 422). */
   public int status() {
      return status;
   }

   /** The reason of the core, empty when the instance gave none. */
   public String reason() {
      return reason;
   }
}
