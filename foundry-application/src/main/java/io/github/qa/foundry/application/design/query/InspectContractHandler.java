package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Handles {@link InspectContract}: the overview of a REST contract, or
 * {@link ContractNotSupported} from the reader for any other contract (E1.11).
 */
public final class InspectContractHandler {
   private final ContractReader contractReader;

   public InspectContractHandler(ContractReader contractReader) {
      this.contractReader = contractReader;
   }

   public ContractOverview handle(InspectContract query) {
      RestContract contract = contractReader.read(query.contract());
      ApiIdentity api = contract.api();
      return new ContractOverview(api.name().value(), api.version().value(), contract.operationKeys());
   }
}
