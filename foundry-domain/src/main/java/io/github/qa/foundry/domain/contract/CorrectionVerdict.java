package io.github.qa.foundry.domain.contract;

import java.util.Optional;

/**
 * The outcome of one finding's correction and, when it is corrected, the edit
 * that corrects it (E1.9).
 */
public record CorrectionVerdict(CorrectionOutcome outcome, Optional<ContractEdit> edit) {
   public CorrectionVerdict {
      if (edit.isPresent() != (outcome == CorrectionOutcome.CORRECTED)) {
         throw new IllegalArgumentException("Only a corrected finding has an edit: " + outcome);
      }
   }

   public static CorrectionVerdict corrected(ContractEdit edit) {
      return new CorrectionVerdict(CorrectionOutcome.CORRECTED, Optional.of(edit));
   }

   public static CorrectionVerdict left(CorrectionOutcome outcome) {
      return new CorrectionVerdict(outcome, Optional.empty());
   }
}
