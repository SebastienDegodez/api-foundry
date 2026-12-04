package io.github.qa.foundry.domain.design;

/** One type observed at a place and how many values had it. */
public record KindShare(ObservedKind kind, int count) {
   DocumentMapping node() {
      return Documents.mapping("type", new DocumentText(kind.type()), "count", new DocumentNumber(count));
   }
}
