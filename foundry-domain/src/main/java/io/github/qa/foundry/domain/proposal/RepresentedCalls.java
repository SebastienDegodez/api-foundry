package io.github.qa.foundry.domain.proposal;

/**
 * How many observed calls a review item stands for: the calls of the class
 * {@code traffic.dedup v1} kept one candidate of (E2.16), from 1.
 */
public record RepresentedCalls(int count) {
   public RepresentedCalls {
      if (count < 1) {
         throw new IllegalArgumentException("An item stands for at least one call: " + count);
      }
   }
}
