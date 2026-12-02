package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.Optional;

/**
 * What the designer reads to resolve a value; no parser type: the values the
 * schema declares, its structure and the constraints on its values.
 */
public record SchemaSpec(DeclaredValues declared, SchemaStructure structure, SchemaConstraints constraints) {
   /** A schema that declares no constraint on its values. */
   public SchemaSpec(DeclaredValues declared, SchemaStructure structure) {
      this(declared, structure, SchemaConstraints.none());
   }

   /** The names of its properties and of its items' properties, at any depth. */
   Stream<String> fieldNames() {
      SchemaMembers members = structure.members();
      return Stream.concat(members.properties().fieldNames(), members.items().stream().flatMap(SchemaSpec::fieldNames));
   }

   /** A string, or a schema that declares no type. */
   boolean isText() {
      return structure.type().isText();
   }

   SchemaType type() {
      return structure.type();
   }

   Optional<String> format() {
      return Optional.ofNullable(structure.type().format());
   }

   Optional<String> pattern() {
      return constraints.pattern();
   }

   NumericRange range() {
      return constraints.range();
   }
}
