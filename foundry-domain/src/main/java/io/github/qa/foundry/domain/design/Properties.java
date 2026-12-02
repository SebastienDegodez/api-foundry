package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The properties of an object schema by name, in contract order, and the names
 * of those it requires.
 */
public final class Properties {
   private final SequencedMap<String, SchemaSpec> byName;
   private final List<String> required;

   public Properties(SequencedMap<String, SchemaSpec> byName, List<String> required) {
      this.byName = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(byName));
      this.required = List.copyOf(required);
   }

   public static Properties none() {
      return new Properties(new LinkedHashMap<>(), List.of());
   }

   /** An object made of the properties whose schema resolves to a value. */
   ExampleValue nominalObject() {
      String members = byName.entrySet().stream().flatMap(property -> member(property).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }

   private static Optional<String> member(Map.Entry<String, SchemaSpec> property) {
      return property.getValue().nominalValue()
            .map(value -> JsonMembers.quoted(property.getKey()) + ":" + value.json());
   }

   /**
    * For each property in contract order: the violations of its own constraints,
    * its omission when required, then the violations of its own properties.
    */
   Stream<ConstraintViolation> violations(FieldPath object) {
      return byName.entrySet().stream().flatMap(property -> {
         FieldPath field = object.then(property.getKey());
         SchemaSpec schema = property.getValue();
         Stream<ConstraintViolation> omission = required.contains(property.getKey())
               ? Stream.of(ConstraintViolation.omitting(field))
               : Stream.empty();
         return Stream.of(schema.ownViolations(field), omission, schema.memberViolations(field))
               .flatMap(violations -> violations);
      });
   }
}
