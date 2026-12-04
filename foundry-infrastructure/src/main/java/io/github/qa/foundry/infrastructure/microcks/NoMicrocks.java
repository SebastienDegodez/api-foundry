package io.github.qa.foundry.infrastructure.microcks;

import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksService;
import io.github.qa.foundry.application.design.port.MicrocksServices;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * No Microcks configured ({@code foundry.microcks.url} unset): its APIs cannot
 * be read, so every read is {@link MicrocksUnavailable}; the other contract
 * sources do not depend on it.
 */
public final class NoMicrocks implements MicrocksContracts, MicrocksServices {
   @Override
   public List<ImportedApi> importedApis() {
      throw new MicrocksUnavailable();
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      throw new MicrocksUnavailable();
   }

   @Override
   public Optional<MicrocksService> serviceOf(ApiIdentity api) {
      throw new MicrocksUnavailable();
   }
}
