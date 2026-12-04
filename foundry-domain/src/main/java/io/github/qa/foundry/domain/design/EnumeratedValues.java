package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/** The values a schema enumerates, in contract order. */
public final class EnumeratedValues {
   private static final String OUTSIDE_PREFIX = "X";

   private final List<ExampleValue> values;

   public EnumeratedValues(List<ExampleValue> values) {
      this.values = List.copyOf(values);
   }

   public static EnumeratedValues none() {
      return new EnumeratedValues(List.of());
   }

   /** Its first values, in contract order, at most that many. */
   List<ExampleValue> first(int count) {
      return values.stream().limit(count).toList();
   }

   boolean contains(ExampleValue value) {
      return values.contains(value);
   }

   /**
    * The enumerated value an observed one is: the same JSON, or the same number
    * ({@code 1.0} is {@code 1}), each read safely (E2.16); none when it is outside
    * the enumeration.
    */
   Optional<ExampleValue> declared(ExampleValue value) {
      if (values.contains(value)) {
         return Optional.of(value);
      }
      return ObservedNumber.of(value).flatMap(number -> values.stream().filter(
            candidate -> ObservedNumber.of(candidate).filter(declared -> declared.compareTo(number) == 0).isPresent())
            .findFirst());
   }

   /** Whether the schema enumerates its values. */
   boolean enumerates() {
      return !values.isEmpty();
   }

   /** Whether the value is one of them; any value when none is enumerated. */
   boolean accepts(ExampleValue value) {
      return values.isEmpty() || contains(value);
   }

   Optional<ExampleValue> first() {
      return values.stream().findFirst();
   }

   /**
    * One representative of the valid partition, its middle value (S, M, L → M),
    * and one value outside it when one can be told (S, M, L → XL); none for no
    * enumeration.
    */
   List<DesignedValue> partitions() {
      if (values.isEmpty()) {
         return List.of();
      }
      return Stream.concat(Stream.of(DesignedValue.of(values.get(values.size() / 2), true)),
            outsider().map(value -> DesignedValue.of(value, false)).stream()).toList();
   }

   /**
    * A text value: {@code X} before the last value until it is outside; a number:
    * the largest plus one; nothing for any other enumeration.
    */
   private Optional<ExampleValue> outsider() {
      if (values.stream().allMatch(ExampleValue::isText)) {
         return Stream.iterate(OUTSIDE_PREFIX + values.getLast().text(), text -> OUTSIDE_PREFIX + text)
               .map(ExampleValue::ofText).filter(candidate -> !values.contains(candidate)).findFirst();
      }
      if (values.stream().allMatch(ExampleValue::isNumber)) {
         return values.stream().map(value -> new BigDecimal(value.json())).max(Comparator.naturalOrder())
               .map(largest -> new ExampleValue(largest.add(BigDecimal.ONE).toPlainString()));
      }
      return Optional.empty();
   }
}
