package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * The values of one example's parameters and bodies: each one is a field of the
 * operation that the {@link ValueComposer} resolves, its origin recorded
 * (E1.8).
 */
final class ExampleValues {
   private static final String BODY = "body";

   private final OperationKey operation;
   private final ValueComposer composer;

   ExampleValues(OperationKey operation, ValueResolution resolution) {
      this.operation = operation;
      this.composer = new ValueComposer(resolution, new ValueRecorder());
   }

   Optional<ExampleValue> parameter(String name, SchemaSpec schema) {
      return composer.resolve(new ValueField(operation, ValuePath.parameter(name), name, schema, Optional.empty()));
   }

   /**
    * The value a technique sets on the field it varies, traced to that technique
    * in place of the value resolved there (E1.2, E1.8).
    */
   ExampleValue designed(ValuePath path, ResolvedValue designed) {
      return composer.designed(path, designed);
   }

   /**
    * The value a technique sets on the parameter it varies, traced to that
    * technique; a path parameter's value is taken from the other examples of the
    * operation (PRD §5).
    */
   ExampleValue designedParameter(String name, SchemaSpec schema, ResolvedValue designed) {
      return composer.designed(new ValueField(operation, ValuePath.parameter(name), name, schema, Optional.empty()),
            designed);
   }

   Optional<ExampleValue> requestBody(SchemaSpec schema) {
      return composer.resolve(new ValueField(operation, ValuePath.requestBody(), BODY, schema, Optional.empty()));
   }

   /**
    * The response body: its schema's value, the first declared example enclosing
    * it; the declared example alone, from the contract, without schema.
    */
   Optional<ExampleValue> responseBody(Optional<SchemaSpec> schema, Optional<ExampleValue> declared) {
      return schema
            .map(bodySchema -> composer
                  .resolve(new ValueField(operation, ValuePath.responseBody(), BODY, bodySchema, declared)))
            .orElseGet(() -> composer.declared(ValuePath.responseBody(), declared));
   }

   ValueTraces traces() {
      return composer.traces();
   }
}
