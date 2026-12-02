package io.github.qa.foundry.app.shared;

/**
 * Refusal of a request that names no contract file in its multipart field
 * {@code contract}: a bad request, never a server error.
 */
public final class ContractFileMissing extends RuntimeException {
   public ContractFileMissing() {
      super("ContractFileMissing");
   }
}
