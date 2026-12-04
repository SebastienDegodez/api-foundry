package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Map;
import java.util.stream.Stream;

/**
 * The exchanges each observed value was seen in (E4.7), field by field, so that
 * a busy field never keeps the values of another from being counted: at most
 * {@value #FIELDS} fields, in the order first seen, each with at most
 * {@value FieldValueTally#MOST} different values. The tally stays bounded
 * whatever the traffic.
 */
final class ObservedValueTally {
   static final int FIELDS = 100;
   private final Map<String, FieldValueTally> fields = new LinkedHashMap<>();

   void observe(TrafficValue value) {
      if (fields.containsKey(value.field()) || fields.size() < FIELDS) {
         fields.computeIfAbsent(value.field(), field -> new FieldValueTally()).observe(value);
      }
   }

   Stream<ObservedValueCount> counts() {
      return fields.values().stream().flatMap(FieldValueTally::counts);
   }
}
