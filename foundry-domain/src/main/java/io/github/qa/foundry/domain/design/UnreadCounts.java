package io.github.qa.foundry.domain.design;

/**
 * What the comparison of an operation did not read (E2.9, §11 Données): the
 * calls whose body is too large or whose reading failed, and the names never
 * listed.
 */
final class UnreadCounts {
   private int calls;
   private int names;

   void unreadCall() {
      calls++;
   }

   void unnamed(int count) {
      names += count;
   }

   int calls() {
      return calls;
   }

   int names() {
      return names;
   }
}
