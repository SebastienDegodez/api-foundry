package io.github.qa.foundry.domain.design;

/**
 * How many observed calls a class holds, from 1: what its candidate stands for
 * (E2.16).
 */
public record CallCount(int value) {
   public CallCount {
      if (value < 1) {
         throw new IllegalArgumentException("A class holds at least one call: " + value);
      }
   }

   static CallCount one() {
      return new CallCount(1);
   }

   CallCount plusOne() {
      return new CallCount(value + 1);
   }
}
