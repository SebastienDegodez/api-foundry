package io.github.qa.foundry.domain.design;

import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * Resolves the nominal value of a schema, rank 1 of PRD §9: the schema's
 * example, then its first enumerated value; an object is made of the values of
 * its properties, an array of the value of its items. Ranks 2 to 6 are out of
 * this resolver.
 */
final class NominalValueResolver {
   private NominalValueResolver() {
   }

   static Optional<ExampleValue> resolve(SchemaSpec schema) {
      if (schema == null) {
         return Optional.empty();
      }
      if (schema.example() != null) {
         return Optional.of(new ExampleValue(schema.example()));
      }
      if (!schema.enumeration().isEmpty()) {
         return Optional.of(new ExampleValue(schema.enumeration().getFirst()));
      }
      if ("object".equals(schema.type())) {
         return Optional.of(objectOf(schema.properties()));
      }
      if ("array".equals(schema.type())) {
         return Optional.of(arrayOf(schema.items()));
      }
      return Optional.empty();
   }

   private static ExampleValue objectOf(Map<String, SchemaSpec> properties) {
      String members = properties.entrySet().stream()
            .flatMap(property -> resolve(property.getValue()).map(value -> member(property.getKey(), value)).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }

   private static ExampleValue arrayOf(SchemaSpec items) {
      return new ExampleValue("[" + resolve(items).map(ExampleValue::json).orElse("") + "]");
   }

   private static String member(String name, ExampleValue value) {
      return "\"" + name.replace("\\", "\\\\").replace("\"", "\\\"") + "\":" + value.json();
   }
}
