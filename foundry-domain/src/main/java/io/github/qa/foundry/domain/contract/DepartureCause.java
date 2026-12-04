package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * Why the traffic departs from a contract there: the rule of
 * {@code diff.classifier v1} that found it ({@code value-outside-enum}) and the
 * values its divergence names, as JSON (E2.9, E2.10).
 */
public record DepartureCause(String rule, List<String> values) {
   public DepartureCause {
      values = List.copyOf(values);
   }
}
