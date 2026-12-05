package io.github.qa.foundry.app.design;

import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksService;
import io.github.qa.foundry.application.design.port.MicrocksServices;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.quarkus.arc.Arc;
import java.util.List;
import java.util.Optional;

/**
 * Microcks' imported APIs and contracts, read once per HTTP request
 * ({@link MicrocksReadsOfRequest}); outside a request (a scheduled task, the
 * traffic receiver), each call reads Microcks.
 */
public final class OncePerRequestMicrocksContracts implements MicrocksContracts, MicrocksServices {
   private final MicrocksContracts microcks;

   public OncePerRequestMicrocksContracts(MicrocksContracts microcks) {
      this.microcks = microcks;
   }

   @Override
   public List<ImportedApi> importedApis() {
      return reads().map(reads -> reads.imported(microcks::importedApis)).orElseGet(microcks::importedApis);
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      return reads().map(reads -> reads.contract(api, microcks::contractOf)).orElseGet(() -> microcks.contractOf(api));
   }

   /** The service of an API, read each time, as Microcks' own reader does. */
   @Override
   public Optional<MicrocksService> serviceOf(ApiIdentity api) {
      return microcks instanceof MicrocksServices services ? services.serviceOf(api) : Optional.empty();
   }

   private static Optional<MicrocksReadsOfRequest> reads() {
      return Optional.ofNullable(Arc.container()).filter(container -> container.requestContext().isActive())
            .map(container -> container.instance(MicrocksReadsOfRequest.class).get());
   }
}
