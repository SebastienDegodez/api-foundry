package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a confidence threshold that is not a decimal from 0 to 1 with at
 * most two decimals (E4.3, E5.3): names the text; the entry point picks the
 * message.
 */
public final class ConfidenceThresholdInvalid extends RuntimeException {
   private final String text;

   public ConfidenceThresholdInvalid(String text) {
      super("ConfidenceThresholdInvalid");
      this.text = text;
   }

   /** The threshold as it was written or typed. */
   public String text() {
      return text;
   }
}
