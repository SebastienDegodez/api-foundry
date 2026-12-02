package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.domain.design.ContractDocument;

/**
 * Handles {@link RetrieveImportedContract}: the contract document of the chosen
 * API, read from Microcks unchanged (E1.1), to inspect and generate from like
 * an uploaded file; {@link ImportedApiNotFound} when Microcks holds no such
 * API.
 */
public final class RetrieveImportedContractHandler {
   private final MicrocksContracts microcks;

   public RetrieveImportedContractHandler(MicrocksContracts microcks) {
      this.microcks = microcks;
   }

   public ContractDocument handle(RetrieveImportedContract query) {
      return microcks.contractOf(query.api()).orElseThrow(() -> new ImportedApiNotFound(query.api()));
   }
}
