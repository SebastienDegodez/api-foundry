package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.port.ContractAudits;
import java.util.List;

/**
 * Handles {@link ListContractAudits}: the last audit of each contract of the
 * caller's team space only (§11 Isolation), under the team's ruleset (E1.18).
 */
public final class ListContractAuditsHandler {
   private final ContractAudits audits;
   private final TeamRulesets rulesets;

   public ListContractAuditsHandler(ContractAudits audits, TeamRulesets rulesets) {
      this.audits = audits;
      this.rulesets = rulesets;
   }

   public AuditOverview handle(ListContractAudits query) {
      return AuditOverview.of(rulesets.of(query.teamSpaceId()), audits.of(query.teamSpaceId()), List.of(), List.of());
   }
}
