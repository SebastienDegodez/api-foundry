package io.github.qa.foundry.domain.proposal;

import java.math.BigDecimal;

/**
 * The explicit rule a team writes to let Foundry accept an item without a
 * person (E4.3, E1.13): it holds the team's valid confidence threshold and
 * accepts an item whose score is present and not below it, whose values hold no
 * origin a person must judge (an AI's, a masked or an unknown one) and that
 * carries no note of its producer. A team that does not write the rule, or
 * writes an invalid threshold, has none: nothing is accepted automatically.
 */
public record AcceptanceRule(BigDecimal threshold) {
   public AcceptanceRule {
      if (threshold.signum() < 0 || threshold.compareTo(BigDecimal.ONE) > 0) {
         throw new IllegalArgumentException("A threshold lies between 0 and 1");
      }
   }

   /** Whether this rule accepts the item of that provenance. */
   boolean accepts(Provenance provenance) {
      ConfidenceScore confidence = provenance.confidence();
      return confidence.score().isPresent() && !confidence.isBelow(threshold) && !confidence.needsAPerson()
            && provenance.notes().isEmpty();
   }

   /**
    * What the journal keeps of an automatic acceptance: the score the item reached
    * and the threshold, {@code 0.95 ≥ 0.90}.
    */
   DecisionReason reasonFor(Provenance provenance) {
      return new DecisionReason(
            provenance.confidence().score().orElseThrow().toPlainString() + " ≥ " + threshold.toPlainString());
   }
}
