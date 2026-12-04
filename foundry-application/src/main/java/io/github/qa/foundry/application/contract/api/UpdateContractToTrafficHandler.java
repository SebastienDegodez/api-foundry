package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.design.api.RetrieveContractDeparturesHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link UpdateContractToTraffic} (E2.10, E2.13). Not delivered yet.
 */
public final class UpdateContractToTrafficHandler {
   public UpdateContractToTrafficHandler(RetrieveContractDeparturesHandler departures,
         RetrieveTeamContractHandler contracts, ContractEditor editor) {
   }

   public ContractCorrection handle(UpdateContractToTraffic query) {
      return new ContractCorrection("", query.api(), "", "openapi.yaml", Optional.empty(), "", "", List.of());
   }
}
