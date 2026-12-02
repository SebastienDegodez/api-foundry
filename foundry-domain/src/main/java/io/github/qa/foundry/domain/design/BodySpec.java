package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** A declared body: its optional schema and its declared examples. */
public record BodySpec(Optional<SchemaSpec> schema, DeclaredExamples examples) {
   /** The first declared example, else the value its schema resolves to. */
   Optional<ExampleValue> nominalValue() {
      return examples.first().or(() -> schema.flatMap(SchemaSpec::nominalValue));
   }
}
