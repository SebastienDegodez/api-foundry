package io.github.qa.foundry.application.contract.port;

/**
 * Refusal: a contract text is not an OpenAPI 3.x document in YAML or JSON, so
 * no rule can read it (E1.9, E1.11). The core returns the reason; the entry
 * point picks the message.
 */
public final class ContractNotReadable extends RuntimeException {
   public ContractNotReadable(Throwable cause) {
      super("ContractNotReadable", cause);
   }

   public ContractNotReadable() {
      super("ContractNotReadable");
   }
}
