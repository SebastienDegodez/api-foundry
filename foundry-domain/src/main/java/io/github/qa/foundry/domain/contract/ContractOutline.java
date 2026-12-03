package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * What the audit rules read of a contract (E1.9): the API it names and its
 * body. Built only by the {@code ContractOutlines} gateway, so no parser type
 * reaches the rules.
 */
public record ContractOutline(ApiIdentity api, OutlineBody body) {
   public OperationOutlines operations() {
      return body.operations();
   }

   public ContractReferences references() {
      return body.terms().references();
   }

   public PropertyNames names() {
      return body.terms().names();
   }
}
