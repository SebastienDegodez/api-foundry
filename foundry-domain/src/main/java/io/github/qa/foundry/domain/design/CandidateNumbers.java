package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.HashMap;
import java.util.Map;

/**
 * Numbers the candidate examples of each operation in arrival order:
 * {@code traffic-1}, {@code traffic-2}…
 */
final class CandidateNumbers {
   private final Map<OperationKey, Integer> numbers = new HashMap<>();

   ExampleName next(OperationKey operation) {
      int number = numbers.merge(operation, 1, Integer::sum);
      return ExampleName.of(ExampleLabel.of(Technique.TRAFFIC), String.valueOf(number));
   }
}
