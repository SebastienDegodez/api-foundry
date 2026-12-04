package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;

/**
 * What a written step sends and expects: each parameter's value as written, by
 * name ({@code orderId} → {@code $steps.createOrder.outputs.orderId}), and its
 * outputs and success criteria.
 */
public record WrittenExchange(SequencedMap<String, String> parameters, WrittenResults results) {
   public WrittenExchange {
      parameters = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(parameters));
   }
}
