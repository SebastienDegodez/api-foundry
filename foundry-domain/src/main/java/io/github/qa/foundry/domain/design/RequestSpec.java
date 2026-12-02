package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Map;
import java.util.Optional;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   /**
    * A note {@code OutsideContract} for each value its schema rejects among those
    * naming a parameter or a property of the body (E1.3).
    */
   List<ValueNote> rejected(Map<String, String> cells) {
      return cells.entrySet().stream()
            .flatMap(cell -> field(cell.getKey())
                  .filter(field -> !ScenarioCell.accepted(field.schema(), cell.getValue())).stream())
            .map(field -> new ValueNote(field.path(), ValueNote.OUTSIDE_CONTRACT)).toList();
   }

   /** The parameter of this name, else the body property of this name. */
   private Optional<RequestField> field(String name) {
      return parameters.schema(name).map(schema -> new RequestField(ValuePath.parameter(name), schema))
            .or(() -> body.flatMap(schema -> schema.structure().members().properties().schema(name))
                  .map(schema -> new RequestField(ValuePath.requestBody().property(name), schema)));
   }

   /** A field of the request a scenario value names: its path and its schema. */
   private record RequestField(ValuePath path, SchemaSpec schema) {
   }

   ExampleRequest nominalRequest(ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), body.flatMap(values::requestBody));
   }
}
