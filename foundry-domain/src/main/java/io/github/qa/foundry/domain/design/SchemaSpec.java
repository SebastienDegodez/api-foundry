package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What the designer reads to resolve a value; no parser type: the values the
 * schema declares and its structure.
 */
public record SchemaSpec(DeclaredValues declared, SchemaStructure structure) {
   /**
    * The nominal value, rank 1 of PRD §9: the schema's example, then its first
    * enumerated value; an object is made of the values of its properties, an array
    * of the value of its items.
    */
   Optional<ExampleValue> nominalValue() {
      return declared.first().or(structure::nominalValue);
   }
}
