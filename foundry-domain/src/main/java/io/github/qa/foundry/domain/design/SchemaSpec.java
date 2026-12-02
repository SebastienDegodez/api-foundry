package io.github.qa.foundry.domain.design;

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
