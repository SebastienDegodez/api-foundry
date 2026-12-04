package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Map;
import java.util.stream.Stream;

/**
 * The exchanges each value of one field was seen in (E4.7), at most
 * {@value #MOST} different values. When it is full, the values seen fewer than
 * {@value DictionaryProposals#THRESHOLD} times are forgotten to make room for a
 * new one, so that unique values, an identifier or a timestamp, never keep a
 * value seen again and again from being counted; a value is not counted only
 * while every counted one is seen often enough to be proposed.
 */
final class FieldValueTally {
   static final int MOST = 1_000;
   private final Map<TrafficValue, Integer> counts = new LinkedHashMap<>();

   void observe(TrafficValue value) {
      if (!counts.containsKey(value) && counts.size() >= MOST) {
         counts.values().removeIf(observations -> observations < DictionaryProposals.THRESHOLD);
      }
      if (counts.containsKey(value) || counts.size() < MOST) {
         counts.merge(value, 1, Integer::sum);
      }
   }

   Stream<ObservedValueCount> counts() {
      return counts.entrySet().stream().map(counted -> new ObservedValueCount(counted.getKey(), counted.getValue()));
   }
}
