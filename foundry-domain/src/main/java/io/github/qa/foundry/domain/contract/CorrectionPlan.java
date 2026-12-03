package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Optional;

/**
 * The corrections of one contract, one per finding of its audit, in the order
 * of the findings (E1.9, E1.15).
 */
public record CorrectionPlan(List<FindingCorrection> values) {
   public CorrectionPlan {
      values = List.copyOf(values);
   }

   /** The edits of the corrected findings, in the order of the findings. */
   public List<ContractEdit> edits() {
      return values.stream().map(correction -> correction.verdict().edit()).flatMap(Optional::stream).toList();
   }

   /**
    * This plan once the editor applied it: an edit it could not apply leaves its
    * finding as it is, {@link CorrectionOutcome#LAYOUT_NOT_SUPPORTED}.
    */
   public CorrectionPlan refusing(List<ContractEdit> refused) {
      return new CorrectionPlan(values.stream().map(correction -> refused(correction, refused)).toList());
   }

   /** How many findings are corrected. */
   public long corrected() {
      return values.stream().filter(FindingCorrection::corrected).count();
   }

   private static FindingCorrection refused(FindingCorrection correction, List<ContractEdit> refused) {
      return correction.verdict().edit().filter(refused::contains)
            .map(edit -> new FindingCorrection(correction.finding(),
                  CorrectionVerdict.left(CorrectionOutcome.LAYOUT_NOT_SUPPORTED)))
            .orElse(correction);
   }
}
