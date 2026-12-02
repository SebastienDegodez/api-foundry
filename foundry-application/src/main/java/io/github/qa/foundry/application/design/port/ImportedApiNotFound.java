package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Refusal: Microcks holds no REST API of this name and version (E1.1). The core
 * returns the reason and the API; the entry point picks the message.
 */
public final class ImportedApiNotFound extends RuntimeException {
   private final ApiIdentity api;

   public ImportedApiNotFound(ApiIdentity api) {
      super("ImportedApiNotFound");
      this.api = api;
   }

   public ApiIdentity api() {
      return api;
   }
}
