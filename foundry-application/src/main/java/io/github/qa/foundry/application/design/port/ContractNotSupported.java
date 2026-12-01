package io.github.qa.foundry.application.design.port;

/**
 * Refusal of a contract that is not OpenAPI 3.x (E1.11). The core returns the
 * reason; the entry point picks the message naming the supported contracts.
 */
public final class ContractNotSupported extends RuntimeException {
   private final String documentName;

   public ContractNotSupported(String documentName) {
      super("ContractNotSupported");
      this.documentName = documentName;
   }

   public String documentName() {
      return documentName;
   }
}
