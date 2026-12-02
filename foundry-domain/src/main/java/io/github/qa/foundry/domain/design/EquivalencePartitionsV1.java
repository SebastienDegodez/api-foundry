package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Function;
import java.util.regex.Pattern;
import java.util.regex.PatternSyntaxException;
import java.util.stream.Stream;

/**
 * {@code equivalence.partitions v1} (PRD §8): one representative per partition
 * of a field's values. An enumeration gives its middle value (valid) and a
 * value outside it (invalid); else a supported format gives the field's nominal
 * value (valid) and a fixed malformed value (invalid); else a pattern gives the
 * field's nominal value when it matches (valid) and the first fixed candidate
 * that does not (invalid). Nothing of these, no value.
 */
public final class EquivalencePartitionsV1 implements DesignAlgorithm {
   private static final AlgorithmRef REF = new AlgorithmRef("equivalence.partitions", 1);
   private static final Map<String, String> MALFORMED = Map.of("email", "not-an-email", "uuid", "not-a-uuid", "date",
         "2026-02-30", "date-time", "2026-02-30T25:00:00Z");
   private static final List<String> PATTERN_CANDIDATES = List.of("-", "0", "a", "A");

   @Override
   public AlgorithmRef ref() {
      return REF;
   }

   @Override
   public List<DesignedValue> values(SchemaSpec field) {
      return Stream
            .<Function<SchemaSpec, List<DesignedValue>>>of(schema -> schema.enumeration().partitions(),
                  EquivalencePartitionsV1::byFormat, EquivalencePartitionsV1::byPattern)
            .map(partition -> partition.apply(field)).filter(values -> !values.isEmpty()).findFirst().orElse(List.of());
   }

   private static List<DesignedValue> byFormat(SchemaSpec field) {
      return Optional.ofNullable(field.format()).map(MALFORMED::get)
            .map(malformed -> partitions(field.nominalValue(), Optional.of(ExampleValue.ofText(malformed))))
            .orElse(List.of());
   }

   private static List<DesignedValue> byPattern(SchemaSpec field) {
      return field.constraints().pattern().flatMap(EquivalencePartitionsV1::compiled)
            .map(pattern -> partitions(
                  field.nominalValue().filter(value -> value.isText() && pattern.matcher(value.text()).find()),
                  PATTERN_CANDIDATES.stream().filter(candidate -> !pattern.matcher(candidate).find())
                        .map(ExampleValue::ofText).findFirst()))
            .orElse(List.of());
   }

   private static Optional<Pattern> compiled(String pattern) {
      try {
         return Optional.of(Pattern.compile(pattern));
      } catch (PatternSyntaxException unreadable) {
         return Optional.empty();
      }
   }

   private static List<DesignedValue> partitions(Optional<ExampleValue> representative,
         Optional<ExampleValue> outsider) {
      return Stream.concat(representative.map(value -> DesignedValue.of(value, true)).stream(),
            outsider.map(value -> DesignedValue.of(value, false)).stream()).toList();
   }
}
