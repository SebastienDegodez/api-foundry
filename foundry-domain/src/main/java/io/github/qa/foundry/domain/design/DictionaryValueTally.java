package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.LinkedHashSet;
import java.util.Map;
import java.util.SequencedSet;
import java.util.stream.Stream;

/**
 * The exchanges each value proposed to one dictionary was seen in (E4.7), at
 * most {@value #MOST} different values. The values seen only once wait in the
 * order first seen: when the tally is full, the oldest of them is forgotten to
 * count a new value, so that unique values, identifiers or timestamps, never
 * keep a value seen again and again from being counted; a new value is not
 * counted only while every counted one was seen at least twice. Each
 * observation costs the same, whatever the tally holds.
 */
final class DictionaryValueTally {
   static final int MOST = 1_000;
   private final Map<TrafficValue, Integer> counts = new LinkedHashMap<>();
   private final SequencedSet<TrafficValue> seenOnce = new LinkedHashSet<>();

   void observe(TrafficValue value) {
      if (counts.containsKey(value)) {
         counts.merge(value, 1, Integer::sum);
         seenOnce.remove(value);
         return;
      }
      if (counts.size() >= MOST && !seenOnce.isEmpty()) {
         counts.remove(seenOnce.removeFirst());
      }
      if (counts.size() < MOST) {
         counts.put(value, 1);
         seenOnce.add(value);
      }
   }

   Stream<ObservedValueCount> counts() {
      return counts.entrySet().stream().map(counted -> new ObservedValueCount(counted.getKey(), counted.getValue()));
   }
}
