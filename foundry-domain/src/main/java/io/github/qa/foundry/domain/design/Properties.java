package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.function.Function;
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
      return object(property -> property.getValue().schema().nominalValue());
   }

   /**
    * The nominal object, the property at the head of the path set to the value, or
    * to a nested object holding it.
    */
   ExampleValue objectWith(FieldPath path, ExampleValue value) {
      return object(property -> {
         SchemaSpec schema = property.getValue().schema();
         return property.getKey().equals(path.head())
               ? Optional.of(path.isLast() ? value : schema.valueWith(path.tail(), value))
               : schema.nominalValue();
      });
   }

   /** The scalar properties, and those of nested objects, under that path. */
   List<RequestField> bodyFields(FieldPath path) {
      return byName.entrySet().stream()
            .flatMap(property -> fields(path.child(property.getKey()), property.getValue().schema()).stream()).toList();
   }

   /**
    * For each property in contract order: the violations of its own constraints,
    * its omission when required, then the violations of its own properties.
    */
   Stream<ConstraintViolation> violations(FieldPath object) {
      return byName.entrySet().stream().flatMap(property -> {
         FieldPath field = object.child(property.getKey());
         SchemaSpec schema = property.getValue().schema();
         Stream<ConstraintViolation> omission = property.getValue().required()
               ? Stream.of(ConstraintViolation.omitting(field))
               : Stream.empty();
         return Stream.of(schema.ownViolations(field), omission, schema.memberViolations(field))
               .flatMap(violations -> violations);
      });
   }

   private static List<RequestField> fields(FieldPath path, SchemaSpec schema) {
      return schema.isScalar() ? List.of(new RequestField(FieldLocation.BODY, path, schema)) : schema.bodyFields(path);
   }

   private ExampleValue object(Function<Map.Entry<String, PropertySpec>, Optional<ExampleValue>> valueOf) {
      String members = byName.entrySet().stream()
            .flatMap(property -> valueOf.apply(property)
                  .map(value -> JsonMembers.quoted(property.getKey()) + ":" + value.json()).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }
}
