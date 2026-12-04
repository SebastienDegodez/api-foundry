package io.github.qa.foundry.domain.design;

import java.util.EnumMap;
import java.util.Map;

/**
 * How many values of each kind a place observed. Integers and numbers together
 * are numbers (PRD §8).
 */
final class KindTally {
   private final Map<ObservedKind, Integer> counts = new EnumMap<>(ObservedKind.class);

   void add(ObservedKind kind) {
      counts.merge(kind, 1, Integer::sum);
   }

   /** How many values were observed, masked ones included. */
   int present() {
      return counts.values().stream().mapToInt(Integer::intValue).sum();
   }

   int masked() {
      return counts.getOrDefault(ObservedKind.MASKED, 0);
   }

   void mergeInto(KindTally target) {
      counts.forEach((kind, count) -> target.counts.merge(kind, count, Integer::sum));
   }

   int objects() {
      return counts.getOrDefault(ObservedKind.OBJECT, 0);
   }

   /**
    * The types observed, an integer counted a number when numbers were seen too.
    */
   KindShares shares() {
      Map<ObservedKind, Integer> typed = new EnumMap<>(counts);
      typed.remove(ObservedKind.MASKED);
      if (typed.containsKey(ObservedKind.NUMBER)) {
         typed.merge(ObservedKind.NUMBER, typed.getOrDefault(ObservedKind.INTEGER, 0), Integer::sum);
         typed.remove(ObservedKind.INTEGER);
      }
      return new KindShares(
            typed.entrySet().stream().map(entry -> new KindShare(entry.getKey(), entry.getValue())).toList());
   }
}
