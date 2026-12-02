package io.github.qa.foundry.domain.proposal;

/**
 * One value of a review item and where it came from (E1.8): its path in the
 * example ({@code response.body.price}), and the value as JSON text with its
 * origin ({@code contract}, {@code generators.format v1}).
 */
public record ValueProvenance(String path, SourcedValue sourced) {
   public ValueProvenance(String path, String value, String origin) {
      this(path, new SourcedValue(value, origin));
   }

   /** The value as JSON text. */
   public String value() {
      return sourced.value();
   }

   /** Its origin ({@code contract}, {@code generators.format v1}). */
   public String origin() {
      return sourced.origin();
   }
}
