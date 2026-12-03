package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;

/**
 * One REST API Microcks imported (E1.1), with the repositories its active
 * main-artifact importers read, when they name a repository of a forge Foundry
 * knows (several when several importers name the API), and its Microcks labels
 * ({@code domain=orders}), which only filter the lists (API ownership rule).
 */
public record ImportedApi(ApiIdentity api, List<RepositoryName> repositories, List<String> labels) {
   public ImportedApi {
      repositories = repositories.stream().distinct().toList();
      labels = List.copyOf(labels);
   }

   /** An API imported without a repository (an uploaded file), without label. */
   public static ImportedApi of(ApiIdentity api) {
      return new ImportedApi(api, List.of(), List.of());
   }
}
