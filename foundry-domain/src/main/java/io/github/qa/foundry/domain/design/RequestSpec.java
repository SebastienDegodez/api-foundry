package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   /**
    * A note {@code OutsideContract} for each parameter, then each property of the
    * body, whose schema rejects the scenario value naming it, matched by
    * normalized name as the Gherkin source gives it its value (E1.3).
    */
   List<ValueNote> rejected(SequencedMap<String, String> cells) {
      Stream<RequestField> parameterFields = parameters.byName().entrySet().stream()
            .map(parameter -> new RequestField(ValuePath.parameter(parameter.getKey()), parameter.getKey(),
                  parameter.getValue()));
      Stream<RequestField> bodyFields = body.stream()
            .flatMap(schema -> schema.structure().members().properties().byName().entrySet().stream())
            .map(property -> new RequestField(ValuePath.requestBody().property(property.getKey()), property.getKey(),
                  property.getValue()));
      return Stream.concat(parameterFields, bodyFields)
            .filter(field -> ScenarioCell.named(cells, field.name())
                  .filter(text -> !ScenarioCell.accepted(field.schema(), text)).isPresent())
            .map(field -> new ValueNote(field.path(), ValueNote.OUTSIDE_CONTRACT)).toList();
   }

   /**
    * A field of the request a scenario value may name: its path, its name and its
    * schema.
    */
   private record RequestField(ValuePath path, String name, SchemaSpec schema) {
   }

   ExampleRequest nominalRequest(ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), body.flatMap(values::requestBody));
   }
}
