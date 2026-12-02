package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * The contract of an API Microcks already imported, read with the same query as
 * the web page ({@code microcks:<API name>:<version>}).
 */
record MicrocksContractSource(ApiIdentity api,
      RetrieveImportedContractHandler retrieveContract) implements ContractSource {
   @Override
   public ContractDocument read() {
      return retrieveContract.handle(new RetrieveImportedContract(api));
   }
}
