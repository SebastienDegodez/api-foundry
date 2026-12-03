package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * The level a finding is reported at (E1.9), SARIF's {@code error} and
 * {@code warning} (E1.19).
 */
public enum RuleLevel {
   ERROR, WARNING;

   /** The level as SARIF writes it: {@code error}, {@code warning}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }
}
