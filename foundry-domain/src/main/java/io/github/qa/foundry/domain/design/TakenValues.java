package io.github.qa.foundry.domain.design;

import java.util.HashSet;
import java.util.Set;

/**
 * The values the examples of one operation already gave one of its path
 * parameters, in one design (PRD §5).
 */
final class TakenValues {
   private final Set<ExampleValue> values = new HashSet<>();

   /** Takes the value; whether no example had taken it yet. */
   boolean take(ExampleValue value) {
      return values.add(value);
   }
}
