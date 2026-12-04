package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * What the example of a step of an existing Arazzo must hold (E3.8): the values
 * the earlier steps propagate to its parameters and the values its criteria ask
 * of its success body.
 */
record StepRequirements(List<PropagatedValue> values, List<FieldCriterion> criteria) {
   StepRequirements {
      values = List.copyOf(values);
      criteria = List.copyOf(criteria);
   }

   /** Whether the example's parameters hold every propagated value. */
   boolean propagatedTo(NamedExample example) {
      return values.stream()
            .allMatch(value -> value.value().equals(example.scalars().parameters().get(value.parameter())));
   }

   /** Whether the example holds every propagated value and every criterion. */
   boolean heldBy(NamedExample example) {
      return propagatedTo(example) && criteria.stream()
            .allMatch(criterion -> criterion.value().equals(example.scalars().body().get(criterion.pointer())));
   }

   /** The values a new example takes, by field name. */
   PropagatedValues source() {
      SequencedMap<String, PropagatedSource> sources = new LinkedHashMap<>();
      values.forEach(value -> sources.put(value.parameter(), value.source()));
      criteria.forEach(criterion -> sources.put(criterion.field(),
            new PropagatedSource(criterion.condition(), criterion.value())));
      return new PropagatedValues(sources);
   }
}
