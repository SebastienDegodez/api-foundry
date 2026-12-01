package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ContractReader;

/**
 * Handles {@link InspectContract}. Skeleton: behaviour comes with the story's
 * delivery.
 */
public final class InspectContractHandler {
   private final ContractReader contractReader;

   public InspectContractHandler(ContractReader contractReader) {
      this.contractReader = contractReader;
   }

   public ContractOverview handle(InspectContract query) {
      return null;
   }
}
