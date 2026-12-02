package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** A declared body: its optional schema and its declared examples. */
public record BodySpec(Optional<SchemaSpec> schema, DeclaredExamples examples) {
   /**
    * The value its schema resolves to, the first declared example enclosing it;
    * that example alone without schema.
    */
   Optional<ExampleValue> nominalValue(ExampleValues values) {
      return values.responseBody(schema, examples.first());
   }
}
