package io.github.qa.foundry.domain.contract;

/**
 * Refusal: the team's {@code .foundry/rules/audit.yaml} names a set, a rule or
 * a level Foundry does not know (E1.18): a typo never silently leaves a rule
 * on. The core returns the reason and the entry; the entry point picks the
 * message.
 */
public final class AuditRulesInvalid extends RuntimeException {
   private final String entry;

   public AuditRulesInvalid(String entry) {
      super("AuditRulesInvalid");
      this.entry = entry;
   }

   /** The entry as written: {@code audit.nameing}, {@code loud}, {@code owasp}. */
   public String entry() {
      return entry;
   }
}
