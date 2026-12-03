package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.domain.contract.ContractAudited;

/**
 * Handles {@link RetrieveContractAudit}: the audit of that key in the caller's
 * team space, or {@link ContractAuditNotFound}, the same refusal for another
 * team space's contract (§11 Isolation).
 */
public final class RetrieveContractAuditHandler {
   private final ContractAudits audits;

   public RetrieveContractAuditHandler(ContractAudits audits) {
      this.audits = audits;
   }

   public ContractAudited handle(RetrieveContractAudit query) {
      return audits.of(query.teamSpaceId()).stream().filter(audited -> audited.key().equals(query.contract()))
            .findFirst().orElseThrow(() -> new ContractAuditNotFound(query.contract()));
   }
}
