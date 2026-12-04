package io.github.qa.foundry.domain.design;

/**
 * Where a field was observed: its place ({@code query}, {@code request},
 * {@code response 201}) and its path in the body ({@code customer.email},
 * {@code lines[].sku}; empty for the body itself).
 */
public record SchemaPath(String place, String path) {
   private static final String DOT = ".";
   private static final String ITEMS = "[]";

   SchemaPath property(String name) {
      return new SchemaPath(place, path.isEmpty() ? name : path + DOT + name);
   }

   SchemaPath items() {
      return new SchemaPath(place, path + ITEMS);
   }
}
