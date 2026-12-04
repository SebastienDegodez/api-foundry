package io.github.qa.foundry.domain.design;

/**
 * The field a divergence is about: its location and its names,
 * {@code customer}, {@code email} in a body, {@code x-request-id} among
 * headers, none for a status.
 */
public record DivergenceField(DivergenceLocation location, FieldPath names) {
   /** The field as written: {@code customer.email}, empty for a status. */
   public String path() {
      return names.text();
   }

   /** The object that holds a body field: the body itself for one at its root. */
   FieldPath parent() {
      return names.isRoot() ? names : new FieldPath(names.names().subList(0, names.names().size() - 1));
   }
}
