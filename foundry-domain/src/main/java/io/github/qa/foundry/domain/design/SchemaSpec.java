package io.github.qa.foundry.domain.design;

/**
 * What the designer reads to resolve a value; no parser type: the values the
 * schema declares, its structure and the constraints on its values.
 */
public record SchemaSpec(DeclaredValues declared, SchemaStructure structure, SchemaConstraints constraints) {
   /** A schema that declares no constraint on its values. */
   public SchemaSpec(DeclaredValues declared, SchemaStructure structure) {
      this(declared, structure, SchemaConstraints.none());
   }
}
