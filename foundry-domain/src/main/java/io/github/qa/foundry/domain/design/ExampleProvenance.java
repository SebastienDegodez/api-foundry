package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Whether a step's example is reused or designed, and the values it takes from
 * the earlier steps.
 */
public record ExampleProvenance(ExampleReuse reuse, List<PropagatedValue> values) {
   public ExampleProvenance {
      values = List.copyOf(values);
   }
}
