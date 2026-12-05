package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.domain.design.ContractDocument;

/**
 * Handles {@link RetrieveChangeableImportedContract} as
 * {@code ProposeImportedApiExamples} does: only a team the owner of the named
 * API admits, any team for a common API ({@code ApiOwnedByAnotherTeam},
 * {@code ApiOwnerUnknown} otherwise, {@code ImportedApiNotFound} when Microcks
 * holds no such API), decided before its contract is read, whatever API the
 * text then describes.
 */
public final class RetrieveChangeableImportedContractHandler {
   private final ApiOwnership ownership;
   private final RetrieveImportedContractHandler contracts;

   public RetrieveChangeableImportedContractHandler(ApiOwnership ownership, RetrieveImportedContractHandler contracts) {
      this.ownership = ownership;
      this.contracts = contracts;
   }

   public ContractDocument handle(RetrieveChangeableImportedContract query) {
      ownership.ofImported(query.api()).requireChangeBy(query.teamSpaceId(), query.api());
      return contracts.handle(new RetrieveImportedContract(query.api()));
   }
}
