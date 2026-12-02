package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Collectors;

/**
 * The properties of an object schema by name, in contract order.
 */
public final class Properties {
   private final SequencedMap<String, SchemaSpec> byName;

   public Properties(SequencedMap<String, SchemaSpec> byName) {
      this.byName = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(byName));
   }

   public static Properties none() {
      return new Properties(new LinkedHashMap<>());
   }

   /** An object made of the properties whose schema resolves to a value. */
   ExampleValue nominalObject() {
      String members = byName.entrySet().stream().flatMap(property -> member(property).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }

   private static Optional<String> member(Map.Entry<String, SchemaSpec> property) {
      String name = property.getKey().replace("\\", "\\\\").replace("\"", "\\\"");
      return property.getValue().nominalValue().map(value -> "\"" + name + "\":" + value.json());
   }
}
