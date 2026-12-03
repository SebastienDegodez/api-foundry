package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.port.ContractAudits;
import java.util.List;

/**
 * Handles {@link ListContractAudits}: the last audit of each contract of the
 * caller's team space only (§11 Isolation), named after the ruleset the audits
 * recorded (E1.18). It never reads the team's rules file: a rules file changed
 * or mistyped since never hides nor renames the audits already made. A contract
 * whose API no team owns is marked common (API ownership rule).
 */
public final class ListContractAuditsHandler {
   private final ContractAudits audits;
   private final CommonApis common;

   public ListContractAuditsHandler(ContractAudits audits, CommonApis common) {
      this.audits = audits;
      this.common = common;
   }

   public AuditOverview handle(ListContractAudits query) {
      return AuditOverview.of(audits.of(query.teamSpaceId()), List.of(), List.of(), common.identities());
   }
}
