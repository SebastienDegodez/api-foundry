package io.github.qa.foundry.domain.design;

import java.util.List;

/** A sequence of a generated document: its elements in their order. */
public record DocumentSequence(List<DocumentNode> elements) implements DocumentNode {
   public DocumentSequence {
      elements = List.copyOf(elements);
   }
}
