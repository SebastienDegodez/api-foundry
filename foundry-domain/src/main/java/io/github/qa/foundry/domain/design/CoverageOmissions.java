package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.EnumMap;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.SequencedMap;

/** How many of each {@link CoverageOmission} one measure made. */
public final class CoverageOmissions {
   private final Map<CoverageOmission, Integer> counts = new EnumMap<>(CoverageOmission.class);

   void add(CoverageOmission omission, int count) {
      counts.merge(omission, count, Integer::sum);
   }

   int count(CoverageOmission omission) {
      return counts.getOrDefault(omission, 0);
   }

   /**
    * The omissions made, in the order of {@link CoverageOmission}, none at zero.
    */
   public SequencedMap<CoverageOmission, Integer> made() {
      SequencedMap<CoverageOmission, Integer> made = new LinkedHashMap<>();
      Arrays.stream(CoverageOmission.values()).filter(omission -> count(omission) > 0)
            .forEach(omission -> made.put(omission, count(omission)));
      return made;
   }
}
