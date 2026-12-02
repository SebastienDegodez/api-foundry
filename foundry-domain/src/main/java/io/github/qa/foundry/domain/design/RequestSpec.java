package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   ExampleRequest nominalRequest() {
      return new ExampleRequest(parameters.nominalValues(), body.flatMap(SchemaSpec::nominalValue));
   }

   /** The nominal request, that one field set to the value. */
   ExampleRequest requestWith(RequestField field, ExampleValue value) {
      if (field.isInBody()) {
         return new ExampleRequest(parameters.nominalValues(),
               body.map(schema -> schema.valueWith(field.path(), value)));
      }
      return new ExampleRequest(parameters.nominalValuesWith(field.path(), value),
            body.flatMap(SchemaSpec::nominalValue));
   }

   /** Its scalar parameters, then the scalar fields of its body. */
   List<RequestField> fields() {
      return Stream.concat(parameters.fields().stream(),
            body.stream().flatMap(schema -> schema.bodyFields(FieldPath.root()).stream())).toList();
   }
}
