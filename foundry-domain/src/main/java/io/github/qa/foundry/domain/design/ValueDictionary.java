package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;

/**
 * One dictionary of the team (E1.1): its file name, the field it targets and
 * its values as text, in file order. It targets a field whose name, in lower
 * case with letters and digits only, is its own field's.
 */
public record ValueDictionary(String file, String field, List<String> values) {
   public ValueDictionary {
      values = List.copyOf(values);
   }

   boolean targets(ValueField valueField) {
      return ValueField.normalized(field).equals(valueField.normalizedName());
   }

   boolean targetsAnyOf(Set<String> normalizedFieldNames) {
      return normalizedFieldNames.contains(ValueField.normalized(field));
   }

   /** The source text a value is drawn with: {@code dictionary <file>}. */
   String source() {
      return ValueOrigin.dictionary(file).source();
   }

   /**
    * One of its values that is a value of the field's type, as JSON, drawn with
    * these draws; none when no value has the field's type.
    */
   Optional<ResolvedValue> valueFor(ValueField valueField, Draws draws) {
      SchemaType type = valueField.schema().type();
      List<String> fitting = values.stream().flatMap(value -> type.literal(value).stream()).toList();
      if (fitting.isEmpty()) {
         return Optional.empty();
      }
      return Optional.of(new ResolvedValue(new ExampleValue(draws.oneOf(fitting)), ValueOrigin.dictionary(file)));
   }
}
