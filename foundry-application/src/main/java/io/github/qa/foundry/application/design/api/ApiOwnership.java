package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwner;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;
import java.util.Optional;

/**
 * The API ownership rule, as Test design applies it (§11 Isolation, E5.6): an
 * API belongs to the team space an administrator bound the repository of its
 * Microcks importer to (Team context's {@code IdentifyRepositoryOwner}); a
 * contract read in a repository, to the team that repository is bound to. An
 * API imported without a repository, or from a repository bound to no team, is
 * common. Reads only; {@code MicrocksUnavailable} when Microcks does not
 * answer.
 */
public final class ApiOwnership {
   private final MicrocksContracts microcks;
   private final IdentifyRepositoryOwnerHandler owners;

   public ApiOwnership(MicrocksContracts microcks, IdentifyRepositoryOwnerHandler owners) {
      this.microcks = microcks;
      this.owners = owners;
   }

   /** Every REST API Microcks imported, with its owner and labels. */
   public List<OwnedApi> imported() {
      return microcks.importedApis().stream().map(this::owned).toList();
   }

   /**
    * The owner of one API Microcks imported; {@link ImportedApiNotFound} when
    * Microcks holds no such API.
    */
   public ApiOwner ofImported(ApiIdentity api) {
      return imported().stream().filter(owned -> owned.api().equals(api)).findFirst().map(OwnedApi::owner)
            .orElseThrow(() -> new ImportedApiNotFound(api));
   }

   /** The owner of the contracts read in this repository. */
   public ApiOwner ofRepository(RepositoryName repository) {
      return owners.handle(new IdentifyRepositoryOwner(Optional.of(repository)));
   }

   private OwnedApi owned(ImportedApi imported) {
      return new OwnedApi(imported.api(), owners.handle(new IdentifyRepositoryOwner(imported.repository())),
            imported.labels());
   }
}
