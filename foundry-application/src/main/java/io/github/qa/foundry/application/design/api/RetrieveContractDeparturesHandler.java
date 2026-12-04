package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import java.util.List;

/**
 * Handles {@link RetrieveContractDepartures} (E2.10, E2.13). Not delivered yet.
 */
public final class RetrieveContractDeparturesHandler {
   public RetrieveContractDeparturesHandler(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal) {
   }

   public ContractDepartures handle(RetrieveContractDepartures query) {
      return new ContractDepartures("", "", "", List.of(), List.of());
   }
}
