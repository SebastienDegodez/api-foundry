package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The value a first design drew for the identifier its operation's path ends
 * with ({@code orderId} of {@code GET /orders/{orderId}}), given again, with
 * its own origin (a dispatch key, a generator, the contract), to that parameter
 * and to the {@code id} of the response body (E3.8): the resource answered is
 * the one the request names, and nobody traces the drawn value to the workflow.
 */
record DrawnIdentifier(String parameter, ResolvedValue drawn) implements ValueSource {
   @Override
   public ValueRank rank() {
      return ValueRank.TECHNIQUE;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      return Optional.of(drawn).filter(value -> field.path().equals(ValuePath.parameter(parameter))
            || field.path().equals(ValuePath.responseBody().property("id")));
   }
}
