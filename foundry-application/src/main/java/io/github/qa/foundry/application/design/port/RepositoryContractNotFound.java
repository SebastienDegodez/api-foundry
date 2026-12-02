package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ContractLocation;

/** Refusal: no contract file at that location (E1.1). */
public final class RepositoryContractNotFound extends RuntimeException {
   private final transient ContractLocation location;

   public RepositoryContractNotFound(ContractLocation location) {
      super("RepositoryContractNotFound");
      this.location = location;
   }

   public ContractLocation location() {
      return location;
   }
}
