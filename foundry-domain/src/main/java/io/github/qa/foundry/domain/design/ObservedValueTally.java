package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Map;
import java.util.stream.Stream;

/**
 * The exchanges each observed value was seen in (E4.7), dictionary by
 * dictionary: each value is counted under the dictionary it is proposed to, so
 * the tally holds at most one {@link DictionaryValueTally} per dictionary of
 * the team folder, whatever field paths the untrusted bodies name; a busy field
 * or a map keyed by identifiers never keeps another dictionary's values from
 * being counted.
 */
final class ObservedValueTally {
   private final Map<String, DictionaryValueTally> dictionaries = new LinkedHashMap<>();

   void observe(ValueDictionary dictionary, TrafficValue value) {
      dictionaries.computeIfAbsent(dictionary.file(), file -> new DictionaryValueTally()).observe(value);
   }

   Stream<ObservedValueCount> counts() {
      return dictionaries.values().stream().flatMap(DictionaryValueTally::counts);
   }
}
