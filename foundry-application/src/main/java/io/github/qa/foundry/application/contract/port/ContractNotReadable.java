package io.github.qa.foundry.application.contract.port;

/**
 * Refusal: a contract text no rule can read (E1.9, E1.11), for one of the
 * reasons of {@link Reason}: it is not an OpenAPI 3.x document in YAML or JSON,
 * or it is refused before being read (too large, aliases that loop or expand, a
 * key written twice). The core returns the reason; the entry point picks the
 * message.
 */
public final class ContractNotReadable extends RuntimeException {
   private final Reason reason;

   public ContractNotReadable(Reason reason, Throwable cause) {
      super("ContractNotReadable", cause);
      this.reason = reason;
   }

   public ContractNotReadable(Reason reason) {
      super("ContractNotReadable");
      this.reason = reason;
   }

   public ContractNotReadable(Throwable cause) {
      this(Reason.NOT_OPENAPI, cause);
   }

   public ContractNotReadable() {
      this(Reason.NOT_OPENAPI);
   }

   public Reason reason() {
      return reason;
   }

   /** Why the contract cannot be read. */
   public enum Reason {
      /** Not an OpenAPI 3.x document in YAML or JSON. */
      NOT_OPENAPI,
      /** Larger than the text a contract may hold. */
      TOO_LARGE,
      /** Aliases that loop (a recursive anchor) or expand beyond the text. */
      ALIASES,
      /** A key written twice in one mapping. */
      DUPLICATE_KEY
   }
}
