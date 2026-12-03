package io.github.qa.foundry.domain.contract;

import java.util.function.Predicate;

/**
 * Decides the corrected version of a contract (E1.9) as a minimal patch
 * (E1.15): for each finding of its last audit, the edit that corrects it, read
 * against the outline of the contract as it is now. {@code audit.references v1}
 * replaces the reference by the one component of its kind closest to it, at
 * most two letters away; {@code audit.error-responses v1} adds the response
 * {@code 400}. A finding the contract no longer holds at its place is not
 * corrected ({@code CONTRACT_CHANGED}); the other rules are never corrected
 * automatically: examples come from a generation, a rename changes the contract
 * for its consumers (E1.14). Pure and deterministic.
 */
public final class ContractCorrector {
   private static final RuleIdentity REFERENCES = new RuleIdentity("audit.references", 1);
   private static final RuleIdentity ERROR_RESPONSES = new RuleIdentity("audit.error-responses", 1);

   private final ContractOutline contract;

   public ContractCorrector(ContractOutline contract) {
      this.contract = contract;
   }

   /** One correction per finding, in the order of the findings. */
   public CorrectionPlan plan(Findings findings) {
      return new CorrectionPlan(
            findings.values().stream().map(finding -> new FindingCorrection(finding, verdict(finding))).toList());
   }

   private CorrectionVerdict verdict(Finding finding) {
      RuleIdentity rule = finding.citation().rule().identity();
      if (rule.equals(REFERENCES)) {
         return reference(finding);
      }
      if (rule.equals(ERROR_RESPONSES)) {
         return response(finding.observation().locations().values().getFirst());
      }
      return CorrectionVerdict.left(CorrectionOutcome.RULE_NOT_CORRECTED);
   }

   private CorrectionVerdict reference(Finding finding) {
      Location place = finding.observation().locations().values().getFirst();
      Predicate<Reference> seen = reference -> reference.location().equals(place)
            && finding.observation().arguments().values().contains(reference.target());
      return contract.references().unresolved().stream().filter(seen).findFirst().map(this::replacement)
            .orElseGet(() -> CorrectionVerdict.left(CorrectionOutcome.CONTRACT_CHANGED));
   }

   private CorrectionVerdict replacement(Reference reference) {
      return contract.references().closestDeclared(reference.target())
            .map(pointer -> CorrectionVerdict.corrected(new ReferenceReplacement(reference, pointer)))
            .orElseGet(() -> CorrectionVerdict.left(CorrectionOutcome.NO_CLOSE_COMPONENT));
   }

   private CorrectionVerdict response(Location place) {
      return contract.operations().values().stream().filter(operation -> operation.location().equals(place))
            .filter(operation -> !operation.responses().declareClientError()).findFirst()
            .map(operation -> CorrectionVerdict.corrected(new ResponseAddition(place, AddedResponse.BAD_REQUEST)))
            .orElseGet(() -> CorrectionVerdict.left(CorrectionOutcome.CONTRACT_CHANGED));
   }
}
