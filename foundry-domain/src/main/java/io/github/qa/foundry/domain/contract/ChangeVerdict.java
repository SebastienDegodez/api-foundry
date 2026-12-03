package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * What one change does to the consumers of a contract, by
 * {@code diff.classifier
 * v1} (E1.14): nothing they rely on, something clients may not handle (a
 * warning), or something that breaks them. From the least to the most severe.
 */
public enum ChangeVerdict {
   COMPATIBLE, RISKY, BREAKING;

   /** The more severe of the two. */
   public ChangeVerdict worst(ChangeVerdict other) {
      if (other.compareTo(this) > 0) {
         return other;
      }
      return this;
   }

   /** The verdict as written: {@code breaking}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }
}
