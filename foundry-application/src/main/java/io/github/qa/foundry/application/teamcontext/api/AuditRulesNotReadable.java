package io.github.qa.foundry.application.teamcontext.api;

/**
 * Refusal: the team's {@code .foundry/rules/audit.yaml} is not the mapping
 * Foundry reads (E1.18): {@code version}, a whole number from 1, {@code sets},
 * a list of names, {@code levels}, a mapping of rule to level. The entry point
 * picks the message.
 */
public final class AuditRulesNotReadable extends RuntimeException {
   public AuditRulesNotReadable() {
      super("AuditRulesNotReadable");
   }
}
