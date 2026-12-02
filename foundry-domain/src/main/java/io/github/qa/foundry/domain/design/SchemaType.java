package io.github.qa.foundry.domain.design;

import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The data type of a schema, as OpenAPI writes it: its type ({@code object},
 * {@code array}, {@code string}…) and its optional format.
 */
public record SchemaType(String name, String format) {
   private static final String OBJECT = "object";
   private static final String ARRAY = "array";
   private static final String STRING = "string";
   /** A value of another JSON type, per declared type (E1.17). */
   private static final Map<String, String> OTHER_TYPE = Map.of(STRING, "12345", "integer", "\"not-an-integer\"",
         "number", "\"not-a-number\"", "boolean", "\"not-a-boolean\"", OBJECT, "\"not-an-object\"", ARRAY,
         "\"not-an-array\"");
   /** An invalid value, per format that has one. */
   private static final Map<String, String> INVALID_FORMAT = Map.of("email", "\"claire.martin\"", "date",
         "\"not-a-date\"", "date-time", "\"not-a-date-time\"", "uuid", "\"not-a-uuid\"", "uri", "\"not a uri\"", "ipv4",
         "\"256.0.0.1\"", "ipv6", "\"not-an-ipv6\"");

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

   boolean isBoolean() {
      return "boolean".equals(name);
   }

   boolean isNumeric() {
      return "integer".equals(name) || "number".equals(name);
   }

   /**
    * One violation of each constraint it declares: its type, then its format when
    * the format has a known invalid value (E1.17).
    */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return Stream
            .of(invalid(OTHER_TYPE, name).map(value -> ConstraintViolation.replacing(field, Constraint.TYPE, value)),
                  invalid(INVALID_FORMAT, format)
                        .map(value -> ConstraintViolation.replacing(field, Constraint.FORMAT, value)))
            .flatMap(Optional::stream);
   }

   private static Optional<ExampleValue> invalid(Map<String, String> values, String key) {
      return Optional.ofNullable(key).map(values::get).map(ExampleValue::new);
   }
}
