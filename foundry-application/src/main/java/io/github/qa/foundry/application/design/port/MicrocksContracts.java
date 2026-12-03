package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * The APIs Microcks has already imported, read as input contracts (E1.1).
 * Foundry only reads Microcks: nothing is ever created, changed or deleted
 * there (PRD principle 5). Refuses with {@link MicrocksUnavailable} when
 * Microcks does not answer.
 */
public interface MicrocksContracts {
   /**
    * The REST APIs Microcks has imported, each with the repository of its main
    * artifact's importer and its labels.
    */
   List<ImportedApi> importedApis();

   /**
    * The contract of one imported API, as Microcks imported it; empty when
    * Microcks holds no such REST API. Refuses with {@link ContractNotSupported}
    * when it holds no OpenAPI contract for it.
    */
   Optional<ContractDocument> contractOf(ApiIdentity api);
}
