package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.domain.contract.AuditedContract;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.Ruleset;

/**
 * Handles {@link AuditContract}: the contract outlined, then audited by the
 * ruleset; {@code ContractNotReadable} when no rule can read it (E1.9).
 */
public final class AuditContractHandler {
   private final ContractOutlines outlines;
   private final Ruleset ruleset;

   public AuditContractHandler(ContractOutlines outlines, Ruleset ruleset) {
      this.outlines = outlines;
      this.ruleset = ruleset;
   }

   public ContractAudit handle(AuditContract query) {
      ContractOutline outline = outlines.outline(query.content());
      return new ContractAudit(new AuditedContract(outline.api(), query.origin()), ruleset.audit(outline));
   }
}
