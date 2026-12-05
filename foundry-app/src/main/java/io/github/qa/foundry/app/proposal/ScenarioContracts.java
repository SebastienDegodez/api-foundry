package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import jakarta.enterprise.context.ApplicationScoped;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * The contract of a generation from scenarios, or of the check of one feature
 * file (E1.3, E1.1): the uploaded file in the multipart field {@code contract},
 * else the API Microcks imported, named by the fields {@code name} and
 * {@code version} ({@code ImportedApiNotFound} when Microcks holds none);
 * {@code ContractFileMissing} when the request names neither.
 */
@ApplicationScoped
public class ScenarioContracts {
   private final RetrieveImportedContractHandler retrieveImportedContract;

   public ScenarioContracts(RetrieveImportedContractHandler retrieveImportedContract) {
      this.retrieveImportedContract = retrieveImportedContract;
   }

   public ContractDocument of(FileUpload contract, String name, String version) {
      if (contract == null && !blank(name) && !blank(version)) {
         return retrieveImportedContract.handle(new RetrieveImportedContract(ApiIdentity.of(name, version)));
      }
      return ContractUpload.document(contract);
   }

   private static boolean blank(String text) {
      return text == null || text.isBlank();
   }
}
