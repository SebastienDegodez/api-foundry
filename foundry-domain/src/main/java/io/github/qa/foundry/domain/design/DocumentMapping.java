package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;

/** A mapping of a generated document: its entries, keys in their order. */
public record DocumentMapping(SequencedMap<String, DocumentNode> entries) implements DocumentNode {
   public DocumentMapping {
      entries = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(entries));
   }
}
