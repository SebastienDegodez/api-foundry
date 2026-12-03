package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * Whether a fact of a contract's shape is gone from the proposed contract or
 * new in it (E1.14).
 */
public enum ChangeSign {
   REMOVED, ADDED;

   /** The sign as written: {@code removed}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }
}
