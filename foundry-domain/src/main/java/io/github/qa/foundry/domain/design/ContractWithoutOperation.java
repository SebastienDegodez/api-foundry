package io.github.qa.foundry.domain.design;

/** Refusal of a contract that declares no operation: nothing to design. */
public final class ContractWithoutOperation extends RuntimeException {
   public ContractWithoutOperation() {
      super("ContractWithoutOperation");
   }
}
