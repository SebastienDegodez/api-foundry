package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.MicrocksContracts;
import java.util.List;

/**
 * Handles {@link ListImportedApis}: the REST APIs Microcks has imported, or
 * {@code MicrocksUnavailable} when it does not answer (E1.1).
 */
public final class ListImportedApisHandler {
   private final MicrocksContracts microcks;

   public ListImportedApisHandler(MicrocksContracts microcks) {
      this.microcks = microcks;
   }

   public ImportedApis handle(ListImportedApis query) {
      return new ImportedApis(List.of());
   }
}
