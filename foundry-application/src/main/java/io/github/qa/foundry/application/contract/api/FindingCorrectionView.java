package io.github.qa.foundry.application.contract.api;

import java.util.List;

/**
 * Published language: what became of one finding (E1.9): its rule
 * ({@code audit.references}) and citation ({@code audit.references v1}), its
 * arguments, its first place (site and line) and how many places it has, the
 * outcome ({@code corrected}, {@code no-close-component},
 * {@code layout-not-supported}, {@code contract-changed},
 * {@code rule-not-corrected}) and, when corrected, the correction: the new
 * reference, or the status of the added response.
 */
public record FindingCorrectionView(String rule, String citation, List<String> arguments, String site, int line,
      int places, String outcome, String correction) {
   public static final String CORRECTED = "corrected";

   public boolean corrected() {
      return CORRECTED.equals(outcome);
   }
}
