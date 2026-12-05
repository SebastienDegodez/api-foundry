package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;

/**
 * The properties of an object schema by name, in contract order, and the names
 * the object requires.
 */
public final class Properties {
   private final SequencedMap<String, SchemaSpec> byName;
   private final List<String> required;

   /** Properties of which the object requires none. */
   public Properties(SequencedMap<String, SchemaSpec> byName) {
      this(byName, List.of());
   }

   /**
    * The properties by name and the names the object requires (E1.16); a required
    * name the object does not declare is ignored.
    */
   public Properties(SequencedMap<String, SchemaSpec> byName, List<String> required) {
      this.byName = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(byName));
      this.required = List.copyOf(required);
   }

   public static Properties none() {
      return new Properties(new LinkedHashMap<>());
   }

   /** Whether it declares the property {@code name} as a boolean. */
   boolean declaresBoolean(String name) {
      return schema(name).filter(SchemaSpec::isBoolean).isPresent();
   }

   /** The names of the properties, in contract order. */
   List<String> names() {
      return List.copyOf(byName.sequencedKeySet());
   }

   /** The names of the required properties, in contract order. */
   List<String> required() {
      return byName.sequencedKeySet().stream().filter(required::contains).toList();
   }

   Stream<String> fieldNames() {
      return byName.entrySet().stream()
            .flatMap(property -> Stream.concat(Stream.of(property.getKey()), property.getValue().fieldNames()));
   }

   Optional<SchemaSpec> schema(String name) {
      return Optional.ofNullable(byName.get(name));
   }

   /** The scalar properties, and those of nested objects, under that path. */
   List<RequestField> bodyFields(FieldPath path) {
      return byName.entrySet().stream()
            .flatMap(property -> fields(path.child(property.getKey()), property.getValue()).stream()).toList();
   }

   /**
    * For each property in contract order: the violations of its own constraints,
    * its omission when required, then the violations of its own properties.
    */
   Stream<ConstraintViolation> violations(FieldPath object) {
      return byName.entrySet().stream().flatMap(property -> {
         FieldPath field = object.child(property.getKey());
         SchemaSpec schema = property.getValue();
         Stream<ConstraintViolation> omission = required.contains(property.getKey())
               ? Stream.of(ConstraintViolation.omitting(field))
               : Stream.empty();
         return Stream.of(schema.ownViolations(field), omission, schema.memberViolations(field))
               .flatMap(violations -> violations);
      });
   }

   /**
    * The scalar properties a body under that path always carries: those the object
    * requires, and those of the nested objects it requires (E2.16).
    */
   List<RequestField> requiredBodyFields(FieldPath path) {
      return byName.entrySet().stream().filter(property -> required.contains(property.getKey()))
            .flatMap(property -> requiredFields(path.child(property.getKey()), property.getValue()).stream()).toList();
   }

   private static List<RequestField> requiredFields(FieldPath path, SchemaSpec schema) {
      return schema.isScalar()
            ? List.of(new RequestField(FieldLocation.BODY, path, schema))
            : schema.requiredBodyFields(path);
   }

   private static List<RequestField> fields(FieldPath path, SchemaSpec schema) {
      return schema.isScalar() ? List.of(new RequestField(FieldLocation.BODY, path, schema)) : schema.bodyFields(path);
   }
}
