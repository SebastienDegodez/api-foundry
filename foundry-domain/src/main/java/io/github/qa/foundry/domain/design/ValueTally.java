package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * The values a value divergence names (E2.9): at most {@value #MOST_VALUES}
 * distinct values with their calls, in the order first seen; the calls of
 * further values and of withheld values counted.
 */
final class ValueTally {
   static final int MOST_VALUES = 5;

   private final SequencedMap<String, Integer> named = new LinkedHashMap<>();
   private final UnnamedValues unnamed = new UnnamedValues();

   void add(NamedValue value) {
      value.json().ifPresentOrElse(this::name, unnamed::withhold);
   }

   List<ValueCount> named() {
      return named.entrySet().stream().map(value -> new ValueCount(value.getKey(), value.getValue())).toList();
   }

   int others() {
      return unnamed.others();
   }

   int withheld() {
      return unnamed.withheld();
   }

   private void name(String json) {
      if (named.containsKey(json) || named.size() < MOST_VALUES) {
         named.merge(json, 1, Integer::sum);
      } else {
         unnamed.other();
      }
   }
}
