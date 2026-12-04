package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a promotion or a discard of a value the team space's memory does
 * not propose (E4.2): unknown, below its threshold, discarded or promoted
 * already, out of bounds, or learned by another team space (§11 Isolation).
 * Names the field and the value as they were asked for; the entry point picks
 * the message.
 */
public final class LearnedValueNotFound extends RuntimeException {
   private final String field;
   private final String value;

   public LearnedValueNotFound(String field, String value) {
      super("LearnedValueNotFound");
      this.field = field;
      this.value = value;
   }

   /** The field asked for. */
   public String field() {
      return field;
   }

   /** The value asked for. */
   public String value() {
      return value;
   }
}
