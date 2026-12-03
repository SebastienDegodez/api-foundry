package io.github.qa.foundry.application.contract.query;

import java.util.List;

/**
 * Handles {@link ListContractAudits}: the last audit of each contract of the
 * caller's team space only (§11 Isolation), named after the ruleset the audits
 * recorded (E1.18). It never reads the team's rules file: a rules file changed
 * or mistyped since never hides nor renames the audits already made. Only the
 * audits the API ownership rule lets the team see now are listed, a contract
 * whose API no team owns marked common ({@link OwnedAudits}).
 */
public final class ListContractAuditsHandler {
   private final OwnedAudits audits;

   public ListContractAuditsHandler(OwnedAudits audits) {
      this.audits = audits;
   }

   public AuditOverview handle(ListContractAudits query) {
      return audits.overview(query.teamSpaceId(), List.of(), List.of());
   }
}
