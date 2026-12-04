package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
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

   /** The same requirements and one more value. */
   StepRequirements with(PropagatedValue value) {
      return new StepRequirements(
            java.util.stream.Stream.concat(values.stream(), java.util.stream.Stream.of(value)).toList(), criteria);
   }

   /**
    * Whether the example's parameters hold every propagated value, as text:
    * Microcks dispatches on the text of a path ({@code 007} is not {@code 7}).
    */
   boolean propagatedTo(NamedExample example) {
      return values.stream()
            .allMatch(value -> value.value().equals(example.scalars().parameters().get(value.parameter())));
   }

   /** Whether the example holds every propagated value and every criterion. */
   boolean heldBy(NamedExample example) {
      return propagatedTo(example) && criteria.stream()
            .allMatch(criterion -> criterion.answeredBy(example.scalars().body().get(criterion.pointer())));
   }

   /**
    * The field of the first criterion the example answers with another value: a
    * criterion its schema refused, as no other source outranks it.
    */
   Optional<String> refusedBy(NamedExample example) {
      return criteria.stream().filter(criterion -> example.scalars().body().containsKey(criterion.pointer()))
            .filter(criterion -> !criterion.answeredBy(example.scalars().body().get(criterion.pointer())))
            .map(FieldCriterion::field).findFirst();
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
