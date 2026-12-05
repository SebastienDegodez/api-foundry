package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.application.design.query.RetrieveChangeableImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveChangeableImportedContractHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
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
   private final RetrieveChangeableImportedContractHandler retrieveChangeableContract;

   public ScenarioContracts(RetrieveImportedContractHandler retrieveImportedContract,
         RetrieveChangeableImportedContractHandler retrieveChangeableContract) {
      this.retrieveImportedContract = retrieveImportedContract;
      this.retrieveChangeableContract = retrieveChangeableContract;
   }

   /** The contract a team space reads: the check of a feature file. */
   public ContractDocument toRead(FileUpload contract, String name, String version) {
      if (imported(contract, name, version)) {
         return retrieveImportedContract.handle(new RetrieveImportedContract(ApiIdentity.of(name, version)));
      }
      return ContractUpload.document(contract);
   }

   /** The contract a team space proposes to change: a generation. */
   public ContractDocument toChange(TeamSpaceId teamSpaceId, FileUpload contract, String name, String version) {
      if (imported(contract, name, version)) {
         return retrieveChangeableContract
               .handle(new RetrieveChangeableImportedContract(teamSpaceId, ApiIdentity.of(name, version)));
      }
      return ContractUpload.document(contract);
   }

   private static boolean imported(FileUpload contract, String name, String version) {
      return contract == null && !blank(name) && !blank(version);
   }

   private static boolean blank(String text) {
      return text == null || text.isBlank();
   }
}
