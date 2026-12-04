package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Set;

/**
 * A body compared with its schema, walked from its root along the declared
 * object schemas (E2.9), at most {@value #DEEPEST} levels: each property its
 * present object requires and the body leaves out; each scalar value outside
 * its schema, as {@code traffic.dedup v1} tells it ({@link FieldPartition}); an
 * object or an array given another value; then each member of an object that
 * declares properties the contract does not declare. Array items,
 * {@code pattern}, {@code format} and {@code additionalProperties} are not
 * judged.
 */
final class BodyComparison {
   static final int DEEPEST = 16;
   private static final String OBJECT = "{";
   private static final String ARRAY = "[";

   private final String part;
   private final CallFindings findings;

   BodyComparison(String part, CallFindings findings) {
      this.part = part;
      this.findings = findings;
   }

   /** Whether a body of that schema is an object whose properties are judged. */
   static boolean declaresObject(SchemaSpec schema) {
      return schema.type().isObject() || !schema.structure().members().properties().names().isEmpty();
   }

   void walk(FieldPath path, SchemaSpec schema, ObservedObject object) {
      findings.judge(DivergencePlace.body(part, path));
      Properties properties = schema.structure().members().properties();
      Set<String> required = Set.copyOf(properties.required());
      List<String> declared = properties.names();
      declared.forEach(name -> property(path.child(name),
            new DeclaredField(required.contains(name), properties.schema(name).orElseThrow()), object));
      if (declared.isEmpty()) {
         return;
      }
      Set<String> known = Set.copyOf(declared);
      findings.unnamed(object.beyond());
      object.names().stream().filter(name -> !known.contains(name)).forEach(name -> undeclared(path.child(name)));
   }

   private void property(FieldPath path, DeclaredField declared, ObservedObject object) {
      object.member(path.last()).ifPresentOrElse(value -> judge(path, declared, value), () -> {
         if (declared.required()) {
            found(path, DivergenceRule.REQUIRED_FIELD_ABSENT, FindingDetail.declared(true, declared.schema()));
         }
      });
   }

   private void judge(FieldPath path, DeclaredField declared, ExampleValue value) {
      SchemaSpec schema = declared.schema();
      if (value.json().startsWith(OBJECT) && declaresObject(schema)) {
         if (path.names().size() < DEEPEST) {
            ObservedObject.read(value).ifPresent(child -> walk(path, schema, child));
         }
         return;
      }
      boolean otherShape = schema.type().isObject() || schema.type().isArray() && !value.json().startsWith(ARRAY);
      if (otherShape) {
         valued(path, DivergenceRule.VALUE_OUTSIDE_TYPE, declared, value);
         return;
      }
      if (schema.isScalar()) {
         FieldPartition.outside(schema, value).ifPresent(rule -> valued(path, rule, declared, value));
      }
   }

   private void undeclared(FieldPath path) {
      if (!ObservedName.listable(path.last())) {
         findings.unnamed(1);
         return;
      }
      found(path, DivergenceRule.FIELD_NOT_DECLARED, FindingDetail.none());
   }

   private void valued(FieldPath path, DivergenceRule rule, DeclaredField declared, ExampleValue value) {
      found(path, rule, FindingDetail.valued(declared, NamedValue.of(path.text(), value)));
   }

   private void found(FieldPath path, DivergenceRule rule, FindingDetail detail) {
      findings.found(DivergenceKey.of(part, DivergenceLocation.BODY, path, rule), detail);
   }
}
