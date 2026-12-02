package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * What the designers read to resolve a value; no parser type: the values the
 * schema declares, its structure and the constraints on its values.
 */
public record SchemaSpec(DeclaredValues declared, SchemaStructure structure, SchemaConstraints constraints) {
   /** A schema that declares no constraint on its values. */
   public SchemaSpec(DeclaredValues declared, SchemaStructure structure) {
      this(declared, structure, SchemaConstraints.none());
   }

   /**
    * The nominal value, rank 1 of PRD §9: the schema's example, then its first
    * enumerated value; an object is made of the values of its properties, an array
    * of the value of its items.
    */
   Optional<ExampleValue> nominalValue() {
      return declared.first().or(structure::nominalValue);
   }

   /**
    * The object made of the nominal values of its properties, the field at that
    * path set to the value.
    */
   ExampleValue valueWith(FieldPath path, ExampleValue value) {
      return structure.objectWith(path, value);
   }

   /** The scalar fields of an object schema, under that path. */
   List<RequestField> bodyFields(FieldPath path) {
      return structure.bodyFields(path);
   }

   boolean isScalar() {
      return structure.isScalar();
   }

   EnumeratedValues enumeration() {
      return declared.enumeration();
   }

   String format() {
      return structure.type().format();
   }
}
