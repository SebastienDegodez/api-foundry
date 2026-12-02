package io.github.qa.foundry.infrastructure.microcks;

import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.net.URI;
import java.time.Duration;
import java.util.List;

/**
 * Reads the APIs Microcks has imported through its REST API, with reads only
 * (E1.1, PRD principle 5).
 */
public final class MicrocksRestContracts implements MicrocksContracts {
   public MicrocksRestContracts(URI microcks, Duration timeout, MicrocksServiceAccount serviceAccount) {
   }

   @Override
   public List<ApiIdentity> importedApis() {
      return List.of();
   }

   @Override
   public ContractDocument contractOf(ApiIdentity api) {
      return new ContractDocument("", "");
   }
}
