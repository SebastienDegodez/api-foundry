package io.github.qa.foundry.domain.design;

import java.util.Locale;

/**
 * Whether a divergence between a contract and its traffic breaks the contract
 * (E2.9): a call outside what it requires or allows breaks it; a call carrying
 * what it does not declare does not.
 */
public enum DivergenceImpact {
   BREAKING, NON_BREAKING;

   /** The impact as written: {@code non-breaking}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** Breaking when either is. */
   DivergenceImpact worst(DivergenceImpact other) {
      if (other == BREAKING) {
         return BREAKING;
      }
      return this;
   }
}
