package io.github.qa.foundry.domain.design;

/**
 * Refusal of a promotion or a discard of a value the team space's traffic does
 * not propose to its dictionaries (E4.7): unknown, observed in too few
 * exchanges, held by its dictionary already, discarded already, out of bounds,
 * or observed by another team space (§11 Isolation). Names the field and the
 * value as they were asked for; the entry point picks the message.
 */
public final class ObservedValueNotFound extends RuntimeException {
   private final String field;
   private final String value;

   public ObservedValueNotFound(String field, String value) {
      super("ObservedValueNotFound");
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
