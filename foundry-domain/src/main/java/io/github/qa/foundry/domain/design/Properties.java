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
 * The properties of an object schema by name, in contract order, each knowing
 * whether the object requires it.
 */
public final class Properties {
   private final SequencedMap<String, PropertySpec> byName;

   /**
    * The properties by name; a required name the object does not declare is
    * ignored.
    */
   public Properties(SequencedMap<String, SchemaSpec> schemas, List<String> required) {
      SequencedMap<String, PropertySpec> properties = new LinkedHashMap<>();
      schemas.forEach((name, schema) -> properties.put(name, new PropertySpec(schema, required.contains(name))));
      this.byName = Collections.unmodifiableSequencedMap(properties);
   }

   public static Properties none() {
      return new Properties(new LinkedHashMap<>(), List.of());
   }

   /** Whether it declares the property {@code name} as a boolean. */
   boolean declaresBoolean(String name) {
      return Optional.ofNullable(byName.get(name)).filter(property -> property.schema().isBoolean()).isPresent();
   }

   /** An object made of the properties whose schema resolves to a value. */
   ExampleValue nominalObject() {
      String members = byName.entrySet().stream().flatMap(property -> member(property).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }

   private static Optional<String> member(Map.Entry<String, PropertySpec> property) {
      return property.getValue().schema().nominalValue()
            .map(value -> JsonMembers.quoted(property.getKey()) + ":" + value.json());
   }

   /**
    * For each property in contract order: the violations of its own constraints,
    * its omission when required, then the violations of its own properties.
    */
   Stream<ConstraintViolation> violations(FieldPath object) {
      return byName.entrySet().stream().flatMap(property -> {
         FieldPath field = object.then(property.getKey());
         SchemaSpec schema = property.getValue().schema();
         Stream<ConstraintViolation> omission = property.getValue().required()
               ? Stream.of(ConstraintViolation.omitting(field))
               : Stream.empty();
         return Stream.of(schema.ownViolations(field), omission, schema.memberViolations(field))
               .flatMap(violations -> violations);
      });
   }
}
