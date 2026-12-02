package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * What the techniques read to resolve a value, to vary it and to violate a
 * constraint; no parser type: the values the schema declares, its structure and
 * the constraints on its values.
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

   /**
    * One violation per constraint, walked from this field through its object
    * properties in contract order (E1.17).
    */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return Stream.concat(ownViolations(field), memberViolations(field));
   }

   boolean isBoolean() {
      return structure.type().isBoolean();
   }

   /** Whether it declares the property {@code name} as a boolean. */
   boolean declaresBoolean(String name) {
      return structure.members().properties().declaresBoolean(name);
   }

   /** The violations of its own constraints: type, format, then pattern. */
   Stream<ConstraintViolation> ownViolations(FieldPath field) {
      return Stream.concat(structure.ownViolations(field), constraints.violations(field));
   }

   Stream<ConstraintViolation> memberViolations(FieldPath field) {
      return structure.memberViolations(field);
   }

   /**
    * A value of this schema the contract does not declare, for an error example of
    * the response {@code status}: a number {@code 999<status>}, any other value
    * the text {@code unknown-<name>-<status>}; the next candidate when the
    * contract declares one.
    */
   ExampleValue absentValue(String name, String status) {
      boolean numeric = structure.isNumeric();
      return Stream.iterate(0, attempt -> attempt + 1)
            .map(attempt -> numeric
                  ? new ExampleValue("999" + status + (attempt == 0 ? "" : attempt))
                  : ExampleValue.ofText("unknown-" + name + "-" + status + (attempt == 0 ? "" : "-" + attempt)))
            .filter(candidate -> !declared.contains(candidate)).findFirst().orElseThrow();
   }
}
