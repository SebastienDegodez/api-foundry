package io.github.qa.foundry.domain.design;

import java.util.Comparator;
import java.util.List;

/**
 * The types observed at a place, each with its count, the largest first, a
 * masked value never one (E2.15). Two types or more, {@code null} aside, are a
 * conflict that Foundry never decides (PRD §8).
 */
public record KindShares(List<KindShare> shares) {
   public KindShares {
      shares = shares.stream().sorted(Comparator.comparingInt(KindShare::count).reversed()).toList();
   }

   /** Whether two types or more, {@code null} aside, were observed. */
   public boolean conflict() {
      return definite().size() > 1;
   }

   List<KindShare> definite() {
      return shares.stream().filter(share -> share.kind().definite()).toList();
   }

   boolean has(ObservedKind kind) {
      return shares.stream().anyMatch(share -> share.kind() == kind);
   }

   DocumentSequence conflictNode() {
      return new DocumentSequence(definite().stream().map(share -> (DocumentNode) share.node()).toList());
   }
}
