package io.github.qa.foundry.domain.design;

import java.util.Locale;

/** The three levels of the divergence rules (E2.11). */
public enum DivergenceLevel {
   ERROR, WARNING, INFO;

   /** The level as written: {@code error}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }
}
