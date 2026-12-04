package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The calls of one undocumented operation and the response statuses they got,
 * in the order each status first appeared: at most {@value #DISTINCT} distinct
 * statuses, a status that is not three digits from {@code 100} to {@code 599}
 * never kept; every call counted (E2.18, §11 Données).
 */
public record ObservedStatuses(SequencedMap<String, Integer> counts, int calls) {
   static final int DISTINCT = 16;
   private static final int DIGITS = 3;

   public ObservedStatuses {
      counts = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(counts));
   }

   /** One call that got that status. */
   static ObservedStatuses of(String status) {
      SequencedMap<String, Integer> counts = new LinkedHashMap<>();
      if (readable(status)) {
         counts.put(status, 1);
      }
      return new ObservedStatuses(counts, 1);
   }

   ObservedStatuses plus(ObservedStatuses other) {
      SequencedMap<String, Integer> merged = new LinkedHashMap<>(counts);
      other.counts.forEach((status, count) -> {
         if (merged.containsKey(status) || merged.size() < DISTINCT) {
            merged.merge(status, count, Integer::sum);
         }
      });
      return new ObservedStatuses(merged, calls + other.calls);
   }

   /** The status most calls got, the first to appear among equals. */
   public Optional<String> mostFrequent() {
      return counts.entrySet().stream().reduce((best, next) -> next.getValue() > best.getValue() ? next : best)
            .map(Map.Entry::getKey);
   }

   private static boolean readable(String status) {
      return status.length() == DIGITS && status.charAt(0) >= '1' && status.charAt(0) <= '5'
            && Character.isDigit(status.charAt(1)) && Character.isDigit(status.charAt(2));
   }
}
