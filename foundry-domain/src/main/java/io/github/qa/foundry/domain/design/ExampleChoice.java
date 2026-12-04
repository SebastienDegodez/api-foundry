package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.function.Function;

/**
 * Chooses the named example a step takes (E3.2, E3.4): the first, in contract
 * order, whose success body holds each criterion's value and whose parameters
 * hold the values the earlier steps' examples produce where the links read
 * them. A name Foundry may not write (over {@value NamedValue#LONGEST}
 * characters, shaped like a secret or reading as a value) is never chosen.
 */
final class ExampleChoice {
   private static final String BODY = "$response.body#";

   private ExampleChoice() {
   }

   static List<NamedExample> nameable(List<NamedExample> examples) {
      return examples.stream().filter(example -> SafeName.writable(example.name())).toList();
   }

   static Optional<NamedExample> coherent(List<NamedExample> candidates, List<FieldCriterion> criteria,
         List<ChainedInput> inputs, Function<StepId, Optional<NamedExample>> producers) {
      return candidates.stream().filter(example -> holds(example, criteria))
            .filter(example -> inputs.stream().allMatch(input -> agrees(example, input, producers))).findFirst();
   }

   private static boolean holds(NamedExample example, List<FieldCriterion> criteria) {
      return criteria.stream()
            .allMatch(criterion -> criterion.value().equals(example.scalars().body().get(criterion.pointer())));
   }

   private static boolean agrees(NamedExample example, ChainedInput input,
         Function<StepId, Optional<NamedExample>> producers) {
      Optional<String> produced = Optional.of(input.output().expression())
            .filter(expression -> expression.startsWith(BODY)).map(expression -> expression.substring(BODY.length()))
            .flatMap(pointer -> producers.apply(input.output().producer())
                  .map(producer -> producer.scalars().body().get(pointer)));
      return produced.map(value -> value.equals(example.scalars().parameters().get(input.parameter().name())))
            .orElse(true);
   }
}
