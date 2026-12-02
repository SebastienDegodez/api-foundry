package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;
import java.util.regex.Pattern;
import java.util.regex.PatternSyntaxException;

/**
 * The text of a scenario cell or step parameter read against the schema of the
 * field it names (E1.3): as JSON, and whether the contract accepts it.
 */
final class ScenarioCell {
   private static final Set<String> NUMBERS = Set.of("number", "integer");
   private static final Set<String> BOOLEANS = Set.of("true", "false");
   private static final String BOOLEAN = "boolean";

   private ScenarioCell() {
   }

   /**
    * The cell as JSON: a number or a boolean as such where the schema asks for one
    * and the text is one, else a JSON string. A number is written as JSON writes
    * it: {@code +5}, {@code 05} and {@code .5} give {@code 5}, {@code 5} and
    * {@code 0.5}.
    */
   static ExampleValue json(SchemaSpec schema, String text) {
      String type = schema.type().name();
      if (BOOLEAN.equals(type) && BOOLEANS.contains(text)) {
         return new ExampleValue(text);
      }
      return number(text).filter(number -> NUMBERS.contains(type)).map(number -> new ExampleValue(number.toString()))
            .orElseGet(() -> new ExampleValue(JsonText.quoted(text)));
   }

   /**
    * The text of the first cell whose normalized name is the field's
    * ({@code Postal_Code} names {@code postalCode}), in the cells' order.
    */
   static Optional<String> named(SequencedMap<String, String> cells, String fieldName) {
      String normalized = ValueField.normalized(fieldName);
      return cells.entrySet().stream().filter(cell -> ValueField.normalized(cell.getKey()).equals(normalized))
            .findFirst().map(Map.Entry::getValue);
   }

   /**
    * Whether the contract accepts the cell for this field: one of its enumerated
    * values, its pattern, a number (whole for an integer) within its range, a
    * boolean.
    */
   static boolean accepted(SchemaSpec schema, String text) {
      return schema.declared().enumeration().accepts(json(schema, text)) && byType(schema, text)
            && schema.pattern().map(pattern -> matches(pattern, text)).orElse(true);
   }

   /**
    * Whether the text matches the contract's pattern; a pattern Java cannot read
    * judges nothing, as the generators give it no value either.
    */
   private static boolean matches(String pattern, String text) {
      try {
         return Pattern.compile(pattern).matcher(text).find();
      } catch (PatternSyntaxException unreadable) {
         return true;
      }
   }

   private static boolean byType(SchemaSpec schema, String text) {
      String type = schema.type().name();
      if (BOOLEAN.equals(type)) {
         return BOOLEANS.contains(text);
      }
      if (!NUMBERS.contains(type)) {
         return true;
      }
      return number(text).filter(number -> !"integer".equals(type) || number.stripTrailingZeros().scale() <= 0)
            .filter(number -> within(schema.range(), number)).isPresent();
   }

   private static boolean within(NumericRange range, BigDecimal number) {
      boolean aboveMinimum = range.minimum().map(bound -> {
         int comparison = number.compareTo(bound.value());
         return bound.exclusive() ? comparison > 0 : comparison >= 0;
      }).orElse(true);
      boolean belowMaximum = range.maximum().map(bound -> {
         int comparison = number.compareTo(bound.value());
         return bound.exclusive() ? comparison < 0 : comparison <= 0;
      }).orElse(true);
      return aboveMinimum && belowMaximum;
   }

   private static Optional<BigDecimal> number(String text) {
      try {
         return Optional.of(new BigDecimal(text.trim()));
      } catch (NumberFormatException notANumber) {
         return Optional.empty();
      }
   }
}
