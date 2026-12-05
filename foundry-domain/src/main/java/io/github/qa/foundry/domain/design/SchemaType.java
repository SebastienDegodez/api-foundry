package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Pattern;
import java.util.Map;
import java.util.stream.Stream;

/**
 * The data type of a schema, as OpenAPI writes it: its type ({@code object},
 * {@code array}, {@code string}…), whether it admits {@code null}, and its
 * optional format.
 */
public record SchemaType(DeclaredType declared, String format) {
   private static final String OBJECT = "object";
   private static final String ARRAY = "array";
   private static final String STRING = "string";
   private static final String INTEGER = "integer";
   private static final String NUMBER = "number";
   private static final String BOOLEAN = "boolean";
   private static final Pattern INTEGER_TEXT = Pattern.compile("-?(0|[1-9][0-9]*)");
   private static final Pattern NUMBER_TEXT = Pattern.compile("-?(0|[1-9][0-9]*)(\\.[0-9]+)?([eE][+-]?[0-9]+)?");
   private static final Pattern BOOLEAN_TEXT = Pattern.compile("true|false");
   /** A value of another JSON type, per declared type (E1.17). */
   private static final Map<String, String> OTHER_TYPE = Map.of(STRING, "12345", INTEGER, "\"not-an-integer\"", NUMBER,
         "\"not-a-number\"", BOOLEAN, "\"not-a-boolean\"", OBJECT, "\"not-an-object\"", ARRAY, "\"not-an-array\"");
   /** An invalid value, per format that has one. */
   private static final Map<String, String> INVALID_FORMAT = Map.of("email", "\"claire.martin\"", "date",
         "\"not-a-date\"", "date-time", "\"not-a-date-time\"", "uuid", "\"not-a-uuid\"", "uri", "\"not a uri\"", "ipv4",
         "\"256.0.0.1\"", "ipv6", "\"not-an-ipv6\"");

   private static final String NULL = "null";

   /** A type of that name and format that admits no {@code null}. */
   public SchemaType(String name, String format) {
      this(DeclaredType.of(name), format);
   }

   public static SchemaType of(String name) {
      return new SchemaType(name, null);
   }

   /** Its type's name; none for an untyped schema. */
   public String name() {
      return declared.name();
   }

   boolean isObject() {
      return OBJECT.equals(name());
   }

   boolean isArray() {
      return ARRAY.equals(name());
   }

   /** A string, or a schema that declares no type. */
   boolean isText() {
      return name() == null || STRING.equals(name());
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

   /**
    * Whether a value as JSON is one of this type: a JSON string for a string, a
    * JSON integer, number or boolean for those types; any value for an untyped
    * schema, an object or an array; {@code null} when the type admits it.
    */
   boolean admits(ExampleValue value) {
      if (declared.nullable() && NULL.equals(value.json().strip())) {
         return true;
      }
      if (isText()) {
         return name() == null || value.isText();
      }
      return Optional.ofNullable(scalarPattern()).map(pattern -> pattern.matcher(value.json()).matches()).orElse(true);
   }

   private Pattern scalarPattern() {
      return switch (name()) {
         case INTEGER -> INTEGER_TEXT;
         case NUMBER -> NUMBER_TEXT;
         case BOOLEAN -> BOOLEAN_TEXT;
         default -> null;
      };
   }

   boolean isBoolean() {
      return BOOLEAN.equals(name());
   }

   boolean isNumeric() {
      return INTEGER.equals(name()) || NUMBER.equals(name());
   }

   /**
    * One violation of each constraint it declares: its type, then its format when
    * the format has a known invalid value (E1.17).
    */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return Stream
            .of(invalid(OTHER_TYPE, name()).map(value -> ConstraintViolation.replacing(field, Constraint.TYPE, value)),
                  invalid(INVALID_FORMAT, format)
                        .map(value -> ConstraintViolation.replacing(field, Constraint.FORMAT, value)))
            .flatMap(Optional::stream);
   }

   private static Optional<ExampleValue> invalid(Map<String, String> values, String key) {
      return Optional.ofNullable(key).map(values::get).map(ExampleValue::new);
   }
}
