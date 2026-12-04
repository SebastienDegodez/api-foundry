package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * The accepted AI answers of a design's gaps, by field address, each with its
 * origin (E4.5, E4.1).
 */
final class GapAnswers {
   private final Map<FieldAddress, ResolvedValue> values;

   GapAnswers(List<Map.Entry<FieldAddress, ResolvedValue>> answers) {
      this.values = answers.stream().collect(Collectors.toUnmodifiableMap(Map.Entry::getKey, Map.Entry::getValue));
   }

   int count() {
      return values.size();
   }

   Optional<ResolvedValue> of(FieldAddress address) {
      return Optional.ofNullable(values.get(address));
   }
}
