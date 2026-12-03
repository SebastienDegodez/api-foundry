package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * The four families of audit rules of E1.9: validity, error responses,
 * examples, naming.
 */
public enum RuleFamily {
   VALIDITY, ERROR_RESPONSES, EXAMPLES, NAMING;

   /** The family as written in a report: {@code error-responses}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
