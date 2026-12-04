package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

/** The accepted AI answers of a design's gaps, by field address (E4.5). */
final class GapAnswers {
   private final Map<FieldAddress, ExampleValue> values;

   GapAnswers(List<Map.Entry<FieldAddress, ExampleValue>> answers) {
      this.values = answers.stream().collect(Collectors.toUnmodifiableMap(Map.Entry::getKey, Map.Entry::getValue));
   }

   int count() {
      return values.size();
   }

   Optional<ExampleValue> of(FieldAddress address) {
      return Optional.ofNullable(values.get(address));
   }
}
