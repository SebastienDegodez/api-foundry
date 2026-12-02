package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.function.Function;
import java.util.stream.Collectors;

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
      return object(property -> property.getValue().nominalValue());
   }

   /**
    * The nominal object, the property at the head of the path set to the value, or
    * to a nested object holding it.
    */
   ExampleValue objectWith(FieldPath path, ExampleValue value) {
      return object(property -> property.getKey().equals(path.head())
            ? Optional.of(path.isLast() ? value : property.getValue().valueWith(path.tail(), value))
            : property.getValue().nominalValue());
   }

   /** The scalar properties, and those of nested objects, under that path. */
   List<RequestField> bodyFields(FieldPath path) {
      return byName.entrySet().stream()
            .flatMap(property -> fields(path.child(property.getKey()), property.getValue()).stream()).toList();
   }

   private static List<RequestField> fields(FieldPath path, SchemaSpec schema) {
      return schema.isScalar() ? List.of(new RequestField(FieldLocation.BODY, path, schema)) : schema.bodyFields(path);
   }

   private ExampleValue object(Function<Map.Entry<String, SchemaSpec>, Optional<ExampleValue>> valueOf) {
      String members = byName.entrySet().stream()
            .flatMap(property -> valueOf.apply(property).map(value -> member(property.getKey(), value)).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }

   private static String member(String name, ExampleValue value) {
      return ExampleValue.ofText(name).json() + ":" + value.json();
   }
}
