package io.github.qa.foundry.domain.contract;

/**
 * What one fact says at its place (E1.14): its kind and, for a type or an enum
 * value, that value; empty otherwise.
 */
public record Facet(FacetKind kind, String value) {
   public Facet {
      if (value == null) {
         throw new IllegalArgumentException("A facet's value is empty, never absent");
      }
   }

   /** A facet without value: an operation, a property, a required flag. */
   public static Facet of(FacetKind kind) {
      return new Facet(kind, "");
   }
}
