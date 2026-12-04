package io.github.qa.foundry.domain.teamcontext;

/**
 * How many times a team confirmed a learned value by correcting a proposal to
 * it (E4.2); proposed for promotion from {@value #THRESHOLD}.
 */
public record Confirmations(int count) {
   static final int THRESHOLD = 3;

   /** The confirmations a value needs before it is proposed for promotion. */
   public static Confirmations threshold() {
      return new Confirmations(THRESHOLD);
   }

   boolean reachThreshold() {
      return count >= THRESHOLD;
   }
}
