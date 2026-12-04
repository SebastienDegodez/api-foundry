package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Map;
import java.util.stream.Stream;

/**
 * The exchanges each observed value was seen in (E4.7), at most {@value #MOST}
 * different values, in the order first seen: a value first seen after them is
 * not counted, so the tally stays bounded whatever the traffic.
 */
final class ObservedValueTally {
   static final int MOST = 10_000;
   private final Map<TrafficValue, Integer> counts = new LinkedHashMap<>();

   void observe(TrafficValue value) {
      if (counts.containsKey(value) || counts.size() < MOST) {
         counts.merge(value, 1, Integer::sum);
      }
   }

   Stream<ObservedValueCount> counts() {
      return counts.entrySet().stream().map(counted -> new ObservedValueCount(counted.getKey(), counted.getValue()));
   }
}
