package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * The references a reader could not resolve, in contract order. No scenario of
 * story #23 reads them; the contract audit (#25) will.
 */
public final class UnresolvedReferences {
   private final List<UnresolvedReference> references;

   public UnresolvedReferences(List<UnresolvedReference> references) {
      this.references = List.copyOf(references);
   }

   public static UnresolvedReferences none() {
      return new UnresolvedReferences(List.of());
   }

   public Stream<UnresolvedReference> stream() {
      return references.stream();
   }
}
