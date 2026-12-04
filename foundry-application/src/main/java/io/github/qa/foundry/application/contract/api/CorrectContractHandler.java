package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.application.contract.query.RetrieveContractAudit;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.design.api.LocatedTeamContract;
import io.github.qa.foundry.application.design.api.RetrieveTeamContract;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.domain.contract.AuditedContract;
import io.github.qa.foundry.domain.contract.ContractCorrector;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.CorrectionPlan;
import io.github.qa.foundry.domain.contract.FindingCorrection;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.ReferenceReplacement;
import io.github.qa.foundry.domain.contract.ResponseAddition;

/**
 * Handles {@link CorrectContract} (E1.9, E1.15): the last audit of that key in
 * the caller's team space ({@code ContractAuditNotFound} otherwise, §11
 * Isolation) and the primary source of its API
 * ({@code ContractIsSecondarySource} otherwise, E2.4), the contract as its
 * source holds it now ({@link ContractNoLongerFound} otherwise) and still the
 * caller's to change, its own or a common API ({@code ApiOwnedByAnotherTeam}
 * otherwise: an importer may have moved it to another team since the audit, API
 * ownership rule), the corrections the domain decides from its outline, applied
 * to its original text by the {@link ContractEditor}. Writes nothing, records
 * nothing.
 */
public final class CorrectContractHandler {
   private final RetrieveContractAuditHandler audits;
   private final RetrieveTeamContractHandler contracts;
   private final ContractOutlines outlines;
   private final ContractEditor editor;

   public CorrectContractHandler(RetrieveContractAuditHandler audits, RetrieveTeamContractHandler contracts,
         ContractOutlines outlines, ContractEditor editor) {
      this.audits = audits;
      this.contracts = contracts;
      this.outlines = outlines;
      this.editor = editor;
   }

   public ContractCorrection handle(CorrectContract query) {
      var audit = audits.primary(new RetrieveContractAudit(query.teamSpaceId(), query.contract())).audit();
      AuditedContract audited = audit.contract();
      LocatedTeamContract located = contracts
            .handle(new RetrieveTeamContract(query.teamSpaceId(), audited.origin().source().identifier(),
                  audited.origin().artifact(), audited.api()))
            .orElseThrow(() -> new ContractNoLongerFound(query.contract()));
      located.contract().owner().requireChangeBy(query.teamSpaceId(), audited.api());
      String current = located.contract().content();
      ContractOutline outline = outlines.outline(current);
      CorrectionPlan planned = new ContractCorrector(outline).plan(audit.report().findings());
      EditedContract edited = editor.edit(current, planned.edits());
      CorrectionPlan applied = planned.refusing(edited.refused());
      return new ContractCorrection(query.contract(), audited.api(), audited.origin().source().identifier(),
            audited.origin().artifact(), located.branch(), current, edited.revised(),
            applied.values().stream().map(CorrectContractHandler::view).toList());
   }

   private static FindingCorrectionView view(FindingCorrection correction) {
      var finding = correction.finding();
      Location first = finding.observation().locations().values().getFirst();
      return new FindingCorrectionView(finding.citation().rule().identity().id(),
            finding.citation().rule().identity().text(), finding.observation().arguments().values(),
            first.site().name(), first.line().number(), finding.observation().locations().values().size(),
            correction.verdict().outcome().identifier(),
            correction.verdict().edit().map(CorrectContractHandler::correction).orElse(""));
   }

   private static String correction(ContractEdit edit) {
      return switch (edit) {
         case ReferenceReplacement replacement -> replacement.corrected();
         case ResponseAddition addition -> addition.response().status();
         default -> "";
      };
   }
}
