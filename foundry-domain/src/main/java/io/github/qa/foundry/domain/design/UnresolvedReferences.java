package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The references a reader could not resolve, in contract order. No scenario of
 * story #23 reads them; the contract audit (#25) will.
 */
public final class UnresolvedReferences {
   private final List<UnresolvedReference> references;

   public UnresolvedReferences(List<UnresolvedReference> references) {
      this.references = List.copyOf(references);
   }
}
