package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The partition of one field's observed value, for {@code traffic.dedup v1}
 * (E2.16): {@code absent} when the call does not carry the field; the value
 * itself for a value the schema enumerates, or a boolean; {@code valid} for any
 * other value the schema allows; {@code outside} for a value it does not allow:
 * its type, its enumeration, its numeric bounds. Traffic is untrusted: a
 * contract's pattern and format are never run on an observed value, and a
 * number Foundry does not read safely ({@link ObservedNumber}) is outside any
 * bound without being parsed. An enumerated number is the declared value it
 * equals ({@code 1.0} is {@code 1}).
 */
record FieldPartition(String text) {
   static final FieldPartition ABSENT = new FieldPartition("absent");
   static final FieldPartition VALID = new FieldPartition("valid");
   static final FieldPartition OUTSIDE = new FieldPartition("outside");

   /** The partition of a value read from a JSON body. */
   static FieldPartition of(SchemaSpec schema, Optional<ExampleValue> observed) {
      return observed.map(value -> judged(schema, value)).orElse(ABSENT);
   }

   /**
    * The partition of a path or query value, a JSON string, read as its
    * parameter's type reads it ({@code 42} a number for an {@code integer}): a
    * text that is no value of that type is outside.
    */
   static FieldPartition ofText(SchemaSpec schema, Optional<ExampleValue> observed) {
      return observed.map(value -> typed(schema, value).map(json -> judged(schema, json)).orElse(OUTSIDE))
            .orElse(ABSENT);
   }

   boolean isOutside() {
      return OUTSIDE.equals(this);
   }

   private static Optional<ExampleValue> typed(SchemaSpec schema, ExampleValue text) {
      if (schema.isText()) {
         return Optional.of(text);
      }
      return schema.type().literal(text.text()).map(ExampleValue::new);
   }

   private static FieldPartition judged(SchemaSpec schema, ExampleValue value) {
      if (!schema.type().admits(value) || !withinBounds(schema.range(), value)) {
         return OUTSIDE;
      }
      if (schema.enumeration().enumerates()) {
         return schema.enumeration().declared(value).map(declared -> new FieldPartition(declared.json()))
               .orElse(OUTSIDE);
      }
      if (schema.isBoolean()) {
         return new FieldPartition(value.json());
      }
      return VALID;
   }

   private static boolean withinBounds(NumericRange range, ExampleValue value) {
      if (!value.isNumber() || range.minimum().isEmpty() && range.maximum().isEmpty()) {
         return true;
      }
      return ObservedNumber.of(value).filter(range::admits).isPresent();
   }
}
