package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Pattern;

/**
 * The data type of a schema, as OpenAPI writes it: its type ({@code object},
 * {@code array}, {@code string}…) and its optional format.
 */
public record SchemaType(String name, String format) {
   private static final String OBJECT = "object";
   private static final String ARRAY = "array";
   private static final String STRING = "string";
   private static final String INTEGER = "integer";
   private static final String NUMBER = "number";
   private static final String BOOLEAN = "boolean";
   private static final Pattern INTEGER_TEXT = Pattern.compile("-?(0|[1-9][0-9]*)");
   private static final Pattern NUMBER_TEXT = Pattern.compile("-?(0|[1-9][0-9]*)(\\.[0-9]+)?([eE][+-]?[0-9]+)?");
   private static final Pattern BOOLEAN_TEXT = Pattern.compile("true|false");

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

   /**
    * A text value of this type as JSON: any text for a string or an untyped
    * schema, a JSON integer, number or boolean for those types; none for an
    * object, an array or a text that is no value of the type.
    */
   Optional<String> literal(String text) {
      if (isText()) {
         return Optional.of(JsonText.quoted(text));
      }
      return Optional.ofNullable(scalarPattern()).filter(pattern -> pattern.matcher(text).matches())
            .map(pattern -> text);
   }

   private Pattern scalarPattern() {
      return switch (name) {
         case INTEGER -> INTEGER_TEXT;
         case NUMBER -> NUMBER_TEXT;
         case BOOLEAN -> BOOLEAN_TEXT;
         default -> null;
      };
   }
}
