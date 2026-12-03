package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.ApiOwnership;

/**
 * Handles {@link ListImportedApis}: every REST API Microcks has imported, each
 * with its owner and labels, since every team reads every API (API ownership
 * rule), or {@code MicrocksUnavailable} when it does not answer (E1.1).
 */
public final class ListImportedApisHandler {
   private final ApiOwnership ownership;

   public ListImportedApisHandler(ApiOwnership ownership) {
      this.ownership = ownership;
   }

   public ImportedApis handle(ListImportedApis query) {
      return new ImportedApis(ownership.imported());
   }
}
