package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/**
 * What a team dictionary holds (E1.1): the field it targets and its values as
 * text, in file order.
 */
public record DictionaryEntries(String field, List<String> values) {
   public DictionaryEntries {
      values = List.copyOf(values);
   }

   boolean targets(ValueField valueField) {
      return ValueField.normalized(field).equals(valueField.normalizedName());
   }

   boolean targetsName(String name) {
      return ValueField.normalized(field).equals(ValueField.normalized(name));
   }

   boolean targetsAnyOf(Set<String> normalizedFieldNames) {
      return normalizedFieldNames.contains(ValueField.normalized(field));
   }

   /**
    * One of its values that is a value of the field's type, as JSON, drawn with
    * these draws; none when no value has the field's type.
    */
   Optional<ExampleValue> valueFor(ValueField valueField, Draws draws) {
      List<String> fitting = fitting(valueField);
      if (fitting.isEmpty()) {
         return Optional.empty();
      }
      return Optional.of(new ExampleValue(draws.oneOf(fitting)));
   }

   /**
    * Every value that is a value of the field's type, as JSON, each drawn in turn
    * among those not drawn yet with these draws.
    */
   Stream<ExampleValue> valuesFor(ValueField valueField, Draws draws) {
      List<String> remaining = new ArrayList<>(fitting(valueField));
      return Stream.generate(() -> remaining.remove(draws.below(remaining.size()))).limit(remaining.size())
            .map(ExampleValue::new);
   }

   private List<String> fitting(ValueField valueField) {
      SchemaType type = valueField.schema().type();
      return values.stream().flatMap(value -> type.literal(value).stream()).toList();
   }
}
