package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/** Schemas of the design unit tests, in a few words each. */
final class Schemas {
   private Schemas() {
   }

   static SchemaSpec scalar(String type) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), SchemaMembers.none()));
   }

   static SchemaSpec withExample(String type, String format, String exampleJson) {
      return new SchemaSpec(
            new DeclaredValues(Optional.ofNullable(exampleJson).map(ExampleValue::new), EnumeratedValues.none()),
            new SchemaStructure(new SchemaType(type, format), SchemaMembers.none()));
   }

   /**
    * An enumeration that also declares the format email: the enumeration comes
    * first.
    */
   static SchemaSpec enumerated(String type, String... jsonValues) {
      return new SchemaSpec(
            new DeclaredValues(Optional.empty(),
                  new EnumeratedValues(Arrays.stream(jsonValues).map(ExampleValue::new).toList())),
            new SchemaStructure(new SchemaType(type, "email"), SchemaMembers.none()));
   }

   static SchemaSpec bounded(String type, NumericBound minimum, NumericBound maximum) {
      return constrained(type,
            new SchemaConstraints(new NumericRange(Optional.ofNullable(minimum), Optional.ofNullable(maximum)),
                  LengthRange.none(), Optional.empty()));
   }

   static SchemaSpec lengths(Integer minimum, Integer maximum) {
      return constrained("string", new SchemaConstraints(NumericRange.none(),
            new LengthRange(Optional.ofNullable(minimum), Optional.ofNullable(maximum)), Optional.empty()));
   }

   static SchemaSpec patterned(String pattern, String exampleJson) {
      return new SchemaSpec(
            new DeclaredValues(Optional.ofNullable(exampleJson).map(ExampleValue::new), EnumeratedValues.none()),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()),
            new SchemaConstraints(NumericRange.none(), LengthRange.none(), Optional.of(pattern)));
   }

   static NumericBound inclusive(String value) {
      return new NumericBound(new BigDecimal(value), false);
   }

   static NumericBound exclusive(String value) {
      return new NumericBound(new BigDecimal(value), true);
   }

   /** An object of these properties, in this order: name, schema, name, schema… */
   static SchemaSpec object(Object... namesAndSchemas) {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      for (int index = 0; index < namesAndSchemas.length; index += 2) {
         properties.put((String) namesAndSchemas[index], (SchemaSpec) namesAndSchemas[index + 1]);
      }
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties, List.of()), Optional.empty())));
   }

   static SchemaSpec array(SchemaSpec items) {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("array"), new SchemaMembers(Properties.none(), Optional.of(items))));
   }

   private static SchemaSpec constrained(String type, SchemaConstraints constraints) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), SchemaMembers.none()),
            constraints);
   }
}
