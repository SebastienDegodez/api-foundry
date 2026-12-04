package io.github.qa.foundry.domain.design;

/**
 * The score of one AI call (§11 Audit): how many of the gaps asked got an
 * answer the field's schema accepted, out of the gaps asked.
 */
public record AiScore(int accepted, int asked) {
   /** The score with two decimals: {@code 0.64} for 16 of 25. */
   public String text() {
      return "";
   }
}
