package io.github.qa.foundry.domain.design;

/**
 * The data type of a schema, as OpenAPI writes it: its type ({@code object},
 * {@code array}, {@code string}…) and its optional format.
 */
public record SchemaType(String name, String format) {
   private static final String OBJECT = "object";
   private static final String ARRAY = "array";
   private static final String STRING = "string";

   public static SchemaType of(String name) {
      return new SchemaType(name, null);
   }

   boolean isObject() {
      return OBJECT.equals(name);
   }

   boolean isArray() {
      return ARRAY.equals(name);
   }

   /** A string, or a schema that declares no type. */
   boolean isText() {
      return name == null || STRING.equals(name);
   }
}
