package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.EnumMap;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.SequencedMap;

/** How many of each {@link Omission} one consolidation made. */
public final class Omissions {
   private final Map<Omission, Integer> counts = new EnumMap<>(Omission.class);

   void add(Omission omission, int count) {
      counts.merge(omission, count, Integer::sum);
   }

   public int count(Omission omission) {
      return counts.getOrDefault(omission, 0);
   }

   /** The omissions made, in the order of {@link Omission}, none at zero. */
   public SequencedMap<Omission, Integer> made() {
      SequencedMap<Omission, Integer> made = new LinkedHashMap<>();
      Arrays.stream(Omission.values()).filter(omission -> count(omission) > 0)
            .forEach(omission -> made.put(omission, count(omission)));
      return made;
   }
}
