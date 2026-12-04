package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * The outputs of a written step, by name, each a runtime expression
 * ({@code orderId} → {@code $response.body#/id}), and the conditions of its
 * success criteria, as written.
 */
public record WrittenResults(SequencedMap<String, String> outputs, List<String> criteria) {
   public WrittenResults {
      outputs = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(outputs));
      criteria = List.copyOf(criteria);
   }
}
