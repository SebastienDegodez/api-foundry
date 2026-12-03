package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Which contract was audited (E1.9): the API it names and where it comes from.
 */
public record AuditedContract(ApiIdentity api, ContractOrigin origin) {
   /**
    * The key of this contract in its team space:
    * {@code microcks:Order API-1.3.yaml}, {@code git:openapi.yaml}.
    */
   public String key() {
      return origin.source().identifier() + ":" + origin.artifact();
   }
}
