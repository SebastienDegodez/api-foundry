package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.List;
import java.util.Optional;
import java.util.regex.Pattern;

/**
 * What the techniques read to resolve a value, to vary it and to violate a
 * constraint; no parser type: the values the schema declares, and its
 * definition, its structure and the constraints on its values.
 */
public record SchemaSpec(DeclaredValues declared, SchemaDefinition definition) {
   public SchemaSpec(DeclaredValues declared, SchemaStructure structure, SchemaConstraints constraints) {
      this(declared, new SchemaDefinition(structure, constraints));
   }

   /** A schema that declares no constraint on its values. */
   public SchemaSpec(DeclaredValues declared, SchemaStructure structure) {
      this(declared, structure, SchemaConstraints.none());
   }

   /** Its type and its members. */
   public SchemaStructure structure() {
      return definition.structure();
   }

   /** The constraints on its values. */
   public SchemaConstraints constraints() {
      return definition.constraints();
   }

   /** The names of its properties and of its items' properties, at any depth. */
   Stream<String> fieldNames() {
      SchemaMembers members = structure().members();
      return Stream.concat(members.properties().fieldNames(), members.items().stream().flatMap(SchemaSpec::fieldNames));
   }

   /**
    * The value the schema itself declares, rank 1 of PRD §9: its example, then its
    * first enumerated value. The values of an example are resolved by the
    * {@link ValueResolution}; the catalogue algorithms read this one.
    */
   Optional<ExampleValue> nominalValue() {
      return declared.first();
   }

   /** The scalar fields of an object schema, under that path. */
   List<RequestField> bodyFields(FieldPath path) {
      return structure().bodyFields(path);
   }

   /** The scalar fields of an object schema it always carries, under that path. */
   List<RequestField> requiredBodyFields(FieldPath path) {
      return structure().requiredBodyFields(path);
   }

   /**
    * The schema as the AI is told about a gap (E4.5): one JSON object of its type,
    * format, pattern, bounds, lengths and {@code multipleOf}; never a value.
    */
   public String description() {
      return SchemaDescription.of(this);
   }

   boolean isScalar() {
      return structure().isScalar();
   }

   /**
    * Whether the schema accepts the value: its type, its enumeration, and for a
    * number its range, for a text its known format, pattern and length.
    */
   boolean accepts(ExampleValue value) {
      return type().admits(value) && enumeration().accepts(value) && SchemaAcceptance.constraintsAdmit(this, value);
   }

   /** An integer or a number. */
   boolean isNumeric() {
      return structure().isNumeric();
   }

   /** A string, or a schema that declares no type. */
   boolean isText() {
      return structure().type().isText();
   }

   SchemaType type() {
      return structure().type();
   }

   EnumeratedValues enumeration() {
      return declared.enumeration();
   }

   Optional<String> format() {
      return Optional.ofNullable(structure().type().format());
   }

   Optional<String> pattern() {
      return constraints().pattern();
   }

   Optional<Pattern> compiledPattern() {
      return constraints().compiledPattern();
   }

   LengthRange length() {
      return constraints().length();
   }

   NumericRange range() {
      return constraints().range();
   }

   /**
    * One violation per constraint, walked from this field through its object
    * properties in contract order (E1.17).
    */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return Stream.concat(ownViolations(field), memberViolations(field));
   }

   boolean isBoolean() {
      return structure().type().isBoolean();
   }

   /** Whether it declares the property {@code name} as a boolean. */
   boolean declaresBoolean(String name) {
      return structure().members().properties().declaresBoolean(name);
   }

   /** The violations of its own constraints: type, format, then pattern. */
   Stream<ConstraintViolation> ownViolations(FieldPath field) {
      return Stream.concat(structure().ownViolations(field), constraints().violations(field));
   }

   Stream<ConstraintViolation> memberViolations(FieldPath field) {
      return structure().memberViolations(field);
   }

   /**
    * A value of this schema the contract does not declare, for an error example of
    * the response {@code status}: a number {@code 999<status>}, any other value
    * the text {@code unknown-<name>-<status>}; the next candidate when the
    * contract declares one.
    */
   ExampleValue absentValue(String name, String status) {
      boolean numeric = structure().isNumeric();
      return Stream.iterate(0, attempt -> attempt + 1)
            .map(attempt -> numeric
                  ? new ExampleValue("999" + status + (attempt == 0 ? "" : attempt))
                  : ExampleValue.ofText("unknown-" + name + "-" + status + (attempt == 0 ? "" : "-" + attempt)))
            .filter(candidate -> !declared.contains(candidate)).findFirst().orElseThrow();
   }
}
