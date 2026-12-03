package io.github.qa.foundry.domain.contract;

/** One finding of an audit and what its correction does (E1.9). */
public record FindingCorrection(Finding finding, CorrectionVerdict verdict) {
   public boolean corrected() {
      return verdict.outcome() == CorrectionOutcome.CORRECTED;
   }
}
