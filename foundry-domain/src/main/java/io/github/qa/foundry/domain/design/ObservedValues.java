package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What an observed call carries that a field of its contract may be read from
 * (E2.16): its path and query values, and its bodies.
 */
record ObservedValues(ObservedParameters parameters, ObservedBodies bodies) {
   Optional<ExampleValue> parameter(String name) {
      return parameters.named(name);
   }

   ObservedDocument body(CallSide side) {
      return side.documentIn(bodies);
   }
}
