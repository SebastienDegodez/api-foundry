package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.domain.contract.Ruleset;
import java.util.List;

/**
 * Handles {@link ListContractAudits}: the last audit of each contract of the
 * caller's team space only (§11 Isolation).
 */
public final class ListContractAuditsHandler {
   private final ContractAudits audits;
   private final Ruleset ruleset;

   public ListContractAuditsHandler(ContractAudits audits, Ruleset ruleset) {
      this.audits = audits;
      this.ruleset = ruleset;
   }

   public AuditOverview handle(ListContractAudits query) {
      return AuditOverview.of(ruleset.identity(), audits.of(query.teamSpaceId()), List.of());
   }
}
