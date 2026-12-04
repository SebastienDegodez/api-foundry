package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.SequencedMap;

/** Short-hands to build the nodes of a generated document. */
final class Documents {
   private Documents() {
   }

   static DocumentMapping mapping(String key, DocumentNode value) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      entries.put(key, value);
      return new DocumentMapping(entries);
   }

   static DocumentMapping mapping(String firstKey, DocumentNode firstValue, String secondKey,
         DocumentNode secondValue) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      entries.put(firstKey, firstValue);
      entries.put(secondKey, secondValue);
      return new DocumentMapping(entries);
   }

   static DocumentText text(String value) {
      return new DocumentText(value);
   }
}
