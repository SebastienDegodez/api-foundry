package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/**
 * One dictionary of the team (E1.1): its file name, and its entries, the field
 * it targets and its values as text, in file order. It targets a field whose
 * name, in lower case with letters and digits only, is its own field's.
 */
public record ValueDictionary(String file, DictionaryEntries entries) {
   public ValueDictionary(String file, String field, List<String> values) {
      this(file, new DictionaryEntries(field, values));
   }

   /** The name of the field it targets, as the file writes it. */
   public String field() {
      return entries.field();
   }

   boolean targets(ValueField valueField) {
      return entries.targets(valueField);
   }

   boolean targetsAnyOf(Set<String> normalizedFieldNames) {
      return entries.targetsAnyOf(normalizedFieldNames);
   }

   /**
    * Whether it targets a field of this name, by the rule of rank 3 (E4.7): its
    * field and the name in lower case with letters and digits only are the same.
    */
   boolean targetsName(String name) {
      return entries.targetsName(name);
   }

   /** Whether it holds this value, as written. */
   boolean holds(String value) {
      return entries.values().contains(value);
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
      return entries.valueFor(valueField, draws).map(value -> new ResolvedValue(value, ValueOrigin.dictionary(file)));
   }

   /** Every value of the field's type, in the order these draws give. */
   Stream<ResolvedValue> valuesFor(ValueField valueField, Draws draws) {
      return entries.valuesFor(valueField, draws).map(value -> new ResolvedValue(value, ValueOrigin.dictionary(file)));
   }
}
