package io.github.qa.foundry.infrastructure.microcks;

import io.github.qa.foundry.application.design.port.MicrocksService;
import io.github.qa.foundry.application.design.port.MicrocksServices;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.net.URI;
import java.time.Duration;
import java.util.Optional;

/**
 * The service Microcks holds for an API, read through its REST API with reads
 * only (E2.10, PRD principles 5 and 7): its identifier, and the address of
 * Microcks' test launcher for it. Foundry never launches a test.
 */
public final class MicrocksRestServices implements MicrocksServices {
   private final MicrocksReads reads;

   public MicrocksRestServices(URI microcks, Duration timeout, MicrocksServiceAccount serviceAccount) {
      this.reads = new MicrocksReads(microcks, timeout, serviceAccount);
   }

   @Override
   public Optional<MicrocksService> serviceOf(ApiIdentity api) {
      return Optional.ofNullable(reads).flatMap(none -> Optional.empty());
   }
}
