package io.github.qa.foundry.app.design;

import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import jakarta.enterprise.context.RequestScoped;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Function;
import java.util.function.Supplier;

/**
 * What one HTTP request has read from Microcks: the APIs it imported, with
 * their importers' repositories ({@code /api/services} and {@code /api/jobs},
 * every page), and each contract read. The API ownership rule asks for them
 * several times in one request (§11 Isolation); Microcks answers once. A read
 * that fails is not kept: the next one asks again.
 */
@RequestScoped
public class MicrocksReadsOfRequest {
   private final Map<ApiIdentity, Optional<ContractDocument>> contracts = new HashMap<>();
   private List<ImportedApi> imported;

   List<ImportedApi> imported(Supplier<List<ImportedApi>> read) {
      if (imported == null) {
         imported = read.get();
      }
      return imported;
   }

   Optional<ContractDocument> contract(ApiIdentity api, Function<ApiIdentity, Optional<ContractDocument>> read) {
      Optional<ContractDocument> kept = contracts.get(api);
      if (kept != null) {
         return kept;
      }
      Optional<ContractDocument> contract = read.apply(api);
      contracts.put(api, contract);
      return contract;
   }
}
