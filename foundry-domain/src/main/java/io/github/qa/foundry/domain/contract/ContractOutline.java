package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;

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
      return body.facts().terms().references();
   }

   public PropertyNames names() {
      return body.facts().terms().names();
   }

   /** The places of the marks of this kind (E1.18). */
   public List<Location> marked(MarkKind kind) {
      return body.facts().marks().of(kind);
   }
}
