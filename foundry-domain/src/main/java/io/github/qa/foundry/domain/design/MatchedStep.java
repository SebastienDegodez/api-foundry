package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;

/**
 * A step matched by a step pattern: the operation of the pattern and the values
 * of its named captures ({@code status: PAID}), in pattern order.
 */
public record MatchedStep(OperationKey operation, SequencedMap<String, String> captures) {
   public MatchedStep {
      captures = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(captures));
   }
}
