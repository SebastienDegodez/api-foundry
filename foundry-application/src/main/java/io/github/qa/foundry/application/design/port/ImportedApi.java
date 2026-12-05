package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;

/**
 * One REST API Microcks imported (E1.1), with the repositories its active
 * main-artifact importers read, when they name a repository of a forge Foundry
 * knows (several when several importers name the API), and its Microcks labels
 * ({@code domain=orders}), which only filter the lists (API ownership rule).
 * Its unlinked repositories are those of main-artifact importers that lost
 * their link to the APIs they import (their last import failed, Microcks no
 * longer names their APIs) and that may import this one: they never make it
 * common.
 */
public record ImportedApi(ApiIdentity api, List<RepositoryName> repositories, List<String> labels,
      List<RepositoryName> unlinkedRepositories) {
   public ImportedApi {
      repositories = repositories.stream().distinct().toList();
      labels = List.copyOf(labels);
      unlinkedRepositories = unlinkedRepositories.stream().distinct().toList();
   }

   /** An API whose importers all still name it. */
   public ImportedApi(ApiIdentity api, List<RepositoryName> repositories, List<String> labels) {
      this(api, repositories, labels, List.of());
   }

   /** An API imported without a repository (an uploaded file), without label. */
   public static ImportedApi of(ApiIdentity api) {
      return new ImportedApi(api, List.of(), List.of());
   }
}
