package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.HashMap;
import java.util.Map;

/**
 * Numbers the candidate examples of each operation in arrival order:
 * {@code traffic-1}, {@code traffic-2}…, after the technique's code rather than
 * its algorithm {@code traffic.dedup}.
 */
final class CandidateNumbers {
   private final Map<OperationKey, Integer> numbers = new HashMap<>();

   ExampleName next(OperationKey operation) {
      int number = numbers.merge(operation, 1, Integer::sum);
      return new ExampleName(Technique.TRAFFIC.text() + "-" + number);
   }
}
