package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.domain.shared.ApiOwner;

/**
 * Handles {@link IdentifyRepositoryOwner}: the team spaces an administrator
 * bound the repository to, the narrowest binding first; common without a
 * repository or without a binding (API ownership rule, E5.6, §11 Isolation).
 */
public final class IdentifyRepositoryOwnerHandler {
   private final InstanceBindings bindings;

   public IdentifyRepositoryOwnerHandler(InstanceBindings bindings) {
      this.bindings = bindings;
   }

   public ApiOwner handle(IdentifyRepositoryOwner query) {
      return query.repository().map(bindings.owners()::ownerOf).orElseGet(ApiOwner::common);
   }
}
