package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.ContractAudited;

/**
 * Handles {@link RetrieveContractAudit}: the audit of that key in the caller's
 * team space, or {@link ContractAuditNotFound}, the same refusal for another
 * team space's contract (§11 Isolation) and for an API that belongs to another
 * team now (API ownership rule, {@link OwnedAudits}).
 */
public final class RetrieveContractAuditHandler {
   private final OwnedAudits audits;

   public RetrieveContractAuditHandler(OwnedAudits audits) {
      this.audits = audits;
   }

   public ContractAudited handle(RetrieveContractAudit query) {
      return audits.one(query.teamSpaceId(), query.contract());
   }

   /**
    * The audit of that key when its contract is the primary source of its API;
    * {@link ContractIsSecondarySource} when it is the secondary, which Foundry
    * never changes (E2.4).
    */
   public ContractAudited primary(RetrieveContractAudit query) {
      return audits.primary(query.teamSpaceId(), query.contract());
   }
}
