package io.github.qa.foundry.domain.design;

/**
 * Where a field was observed: its place ({@code query}, {@code request},
 * {@code response 201}) and its path in the body ({@code customer.email},
 * {@code lines[].sku}; empty for the body itself).
 */
public record SchemaPath(String place, String path) {
   private static final String DOT = ".";
   private static final String ITEMS = "[]";
   private static final String ENTRIES = "*";

   SchemaPath property(String name) {
      return new SchemaPath(place, path.isEmpty() ? name : path + DOT + name);
   }

   /** The entries of a map keyed by values, written {@code *}. */
   SchemaPath entries() {
      return property(ENTRIES);
   }

   /**
    * Whether it stands for the entries of a map: any number of them, none
    * required.
    */
   public boolean namesEntries() {
      return path.equals(ENTRIES) || path.endsWith(DOT + ENTRIES);
   }

   SchemaPath items() {
      return new SchemaPath(place, path + ITEMS);
   }
}
