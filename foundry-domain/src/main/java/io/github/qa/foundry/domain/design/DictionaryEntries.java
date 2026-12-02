package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;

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

   boolean targetsAnyOf(Set<String> normalizedFieldNames) {
      return normalizedFieldNames.contains(ValueField.normalized(field));
   }

   /**
    * One of its values that is a value of the field's type, as JSON, drawn with
    * these draws; none when no value has the field's type.
    */
   Optional<ExampleValue> valueFor(ValueField valueField, Draws draws) {
      SchemaType type = valueField.schema().type();
      List<String> fitting = values.stream().flatMap(value -> type.literal(value).stream()).toList();
      if (fitting.isEmpty()) {
         return Optional.empty();
      }
      return Optional.of(new ExampleValue(draws.oneOf(fitting)));
   }
}
