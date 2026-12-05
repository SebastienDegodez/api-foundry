package io.github.qa.foundry.domain.teamcontext;

/**
 * A retention of a team space's traffic refused (§11 Données, H3): the text as
 * typed and the bound it breaks.
 */
public final class RetentionDaysInvalid extends IllegalArgumentException {
   private final String text;
   private final RetentionBound bound;

   public RetentionDaysInvalid(String text, RetentionBound bound) {
      super("RetentionDaysInvalid");
      this.text = text;
      this.bound = bound;
   }

   public String text() {
      return text;
   }

   public RetentionBound bound() {
      return bound;
   }
}
