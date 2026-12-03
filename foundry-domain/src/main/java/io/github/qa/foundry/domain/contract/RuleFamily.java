package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * The families of audit rules: validity, error responses, examples, naming
 * (E1.9), and security, the rules inspired by the OWASP API Top 10 (E1.18).
 */
public enum RuleFamily {
   VALIDITY, ERROR_RESPONSES, EXAMPLES, NAMING, SECURITY;

   /** The family as written in a report: {@code error-responses}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
