package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * A scalar schema as the AI is told about it (E4.5), as one JSON object: its
 * type and format, its pattern, its bounds, lengths and {@code multipleOf}.
 * Never a value: no example, no enumeration.
 */
final class SchemaDescription {
   private SchemaDescription() {
   }

   static String of(SchemaSpec schema) {
      NumericRange range = schema.range();
      LengthRange length = schema.length();
      return Stream.of(text("type", Optional.ofNullable(schema.type().name())), text("format", schema.format()),
            text("pattern", schema.pattern()), bound("minimum", range.minimum()), bound("maximum", range.maximum()),
            number("multipleOf", range.multipleOf().map(step -> step.toPlainString())),
            number("minLength", length.minimum().map(String::valueOf)),
            number("maxLength", length.maximum().map(String::valueOf))).flatMap(Optional::stream)
            .collect(Collectors.joining(",", "{", "}"));
   }

   private static Optional<String> text(String key, Optional<String> value) {
      return value.map(text -> JsonText.quoted(key) + ":" + JsonText.quoted(text));
   }

   private static Optional<String> number(String key, Optional<String> value) {
      return value.map(number -> JsonText.quoted(key) + ":" + number);
   }

   private static Optional<String> bound(String key, Optional<NumericBound> bound) {
      return bound.map(declared -> JsonText.quoted(key) + ":" + declared.value().toPlainString()
            + (declared.exclusive() ? "," + JsonText.quoted("exclusive" + capitalized(key)) + ":true" : ""));
   }

   private static String capitalized(String key) {
      return Character.toUpperCase(key.charAt(0)) + key.substring(1);
   }
}
