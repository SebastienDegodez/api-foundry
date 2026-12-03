package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;
import java.util.Optional;

/**
 * One REST API Microcks imported (E1.1), with the repository its main
 * artifact's importer reads, when that importer names a repository of a forge
 * Foundry knows, and its Microcks labels ({@code domain=orders}), which only
 * filter the lists (API ownership rule).
 */
public record ImportedApi(ApiIdentity api, Optional<RepositoryName> repository, List<String> labels) {
   public ImportedApi {
      labels = List.copyOf(labels);
   }

   /** An API imported without a repository (an uploaded file), without label. */
   public static ImportedApi of(ApiIdentity api) {
      return new ImportedApi(api, Optional.empty(), List.of());
   }
}
