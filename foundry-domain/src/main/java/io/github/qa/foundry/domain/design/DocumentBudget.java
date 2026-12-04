package io.github.qa.foundry.domain.design;

/**
 * What a whole consolidation may spend, all its operations together (§11
 * Données, cost): at most {@value #PLACES} places, each a field of the
 * document, so that the document stays well under what an OpenAPI parser reads
 * (3 Mi code points), the longest names nested the deepest included. It counts
 * the {@link Omissions} of the consolidation.
 */
final class DocumentBudget {
   static final int PLACES = 4_000;

   private final Omissions omissions;
   private int places = PLACES;

   DocumentBudget(Omissions omissions) {
      this.omissions = omissions;
   }

   /** Takes one place of the document, when one is left. */
   boolean place() {
      boolean left = places > 0;
      places -= left ? 1 : 0;
      return left;
   }

   void omit(Omission omission, int count) {
      if (count > 0) {
         omissions.add(omission, count);
      }
   }
}
