package io.github.qa.foundry.domain.design;

/**
 * The calls of a value divergence whose value is not named (E2.9): those of a
 * value beyond the first {@value ValueTally#MOST_VALUES}, and those whose value
 * is withheld.
 */
final class UnnamedValues {
   private int others;
   private int withheld;

   void other() {
      others++;
   }

   void withhold() {
      withheld++;
   }

   int others() {
      return others;
   }

   int withheld() {
      return withheld;
   }
}
