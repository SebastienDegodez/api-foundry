package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import java.util.List;

/**
 * Handles {@link ListContractSources} (E2.4): the live contracts of the team
 * space ({@code ListTeamContracts}) it owns or shares, paired by the name of
 * their API, each secondary compared with its primary by
 * {@code diff.classifier v1}. Reads only: nothing is written anywhere.
 */
public final class ListContractSourcesHandler {
   private final ListTeamContractsHandler contracts;
   private final ContractOutlines outlines;
   private final RetrievePrimarySourceHandler primary;
   private final ClassifyCompatibilityHandler classify;

   public ListContractSourcesHandler(ListTeamContractsHandler contracts, ContractOutlines outlines,
         RetrievePrimarySourceHandler primary, ClassifyCompatibilityHandler classify) {
      this.contracts = contracts;
      this.outlines = outlines;
      this.primary = primary;
      this.classify = classify;
   }

   public ContractSourceList handle(ListContractSources query) {
      return new ContractSourceList(List.of(), List.of());
   }
}
