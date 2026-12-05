package io.github.qa.foundry.application.design.port;

/**
 * Why the AI was called (E1.7, §11 Audit): gaps no written output answers yet
 * (a first generation, or an operation changed since), or a regeneration a
 * person asked for.
 */
public enum AiCallReason {
   UNWRITTEN_GAPS("unwritten-gaps"), REQUESTED_REGENERATION("requested-regeneration");

   private final String text;

   AiCallReason(String text) {
      this.text = text;
   }

   /** The reason as the journal writes it. */
   public String text() {
      return text;
   }

   /**
    * The reason the journal wrote; any other text, or none, is a call about
    * unwritten gaps.
    */
   public static AiCallReason withText(String text) {
      return REQUESTED_REGENERATION.text.equals(text) ? REQUESTED_REGENERATION : UNWRITTEN_GAPS;
   }
}
