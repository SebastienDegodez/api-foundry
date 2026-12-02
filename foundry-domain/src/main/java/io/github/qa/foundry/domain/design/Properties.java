package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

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

   /** The properties by name and the names the object requires (E1.16). */
   public Properties(SequencedMap<String, SchemaSpec> byName, List<String> required) {
      this.byName = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(byName));
      this.required = List.copyOf(required);
   }

   public static Properties none() {
      return new Properties(new LinkedHashMap<>());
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
}
