package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The value a first design drew for the identifier its operation's path ends
 * with ({@code orderId} of {@code GET /orders/{orderId}}), given again, with
 * its own origin (a dispatch key, a generator, the contract), to that parameter
 * and to the {@code id} of the response body when its schema accepts it (E3.8):
 * the resource answered is the one the request names, and nobody traces the
 * drawn value to the workflow.
 */
record DrawnIdentifier(String parameter, ResolvedValue drawn) implements ValueSource {
   @Override
   public ValueRank rank() {
      return ValueRank.TECHNIQUE;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      if (field.path().equals(ValuePath.parameter(parameter))) {
         return Optional.of(drawn);
      }
      return Optional.of(field).filter(asked -> asked.path().equals(ValuePath.responseBody().property("id")))
            .filter(asked -> !asked.schema().type().isObject() && !asked.schema().type().isArray())
            .flatMap(asked -> written(asked.schema()));
   }

   /**
    * The drawn value written against the {@code id}'s schema, origin kept; none
    * when that schema refuses it ({@code ORD-0} for an integer), so that the
    * {@code id} is left to the other sources.
    */
   private Optional<ResolvedValue> written(SchemaSpec schema) {
      String text = drawn.value().text();
      return Optional.of(text).filter(accepted -> ScenarioCell.accepted(schema, accepted))
            .map(accepted -> new ResolvedValue(ScenarioCell.json(schema, accepted), drawn.origin()));
   }
}
