package io.github.qa.foundry.domain.proposal;

/**
 * What a person decides on an item, and why (E1.13): a decision, never
 * {@code PENDING}.
 */
public record Verdict(Decision decision, DecisionReason reason) {
   public Verdict {
      if (decision == Decision.PENDING) {
         throw new IllegalArgumentException("A verdict decides: " + decision);
      }
   }

   /** An acceptance, with no reason. */
   public static Verdict accepted() {
      return new Verdict(Decision.ACCEPTED, DecisionReason.none());
   }

   /**
    * A correction, the journal keeping the value it replaced and the new one
    * (E5.1).
    */
   public static Verdict corrected(DecisionReason reason) {
      return new Verdict(Decision.CORRECTED, reason);
   }

   /** A rejection, for that reason. */
   public static Verdict rejected(DecisionReason reason) {
      return new Verdict(Decision.REJECTED, reason);
   }
}
