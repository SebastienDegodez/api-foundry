package io.github.qa.foundry.domain.design;

/**
 * The observed calls of a contract left out because their class came after the
 * contract had the most classes it keeps (E2.16): counted, so that the cut is
 * said, never silent.
 */
final class LeftOutCalls {
   private long count;

   void add() {
      count++;
   }

   long count() {
      return count;
   }
}
