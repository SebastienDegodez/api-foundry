package io.github.qa.foundry.domain.design;

import java.util.Locale;

/**
 * Where a divergence sits in a call (E2.9): a body, a query or path parameter,
 * a response header, or the status itself.
 */
public enum DivergenceLocation {
   BODY, QUERY, PATH, HEADER, STATUS;

   /** The location as written: {@code header}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }
}
