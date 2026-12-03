package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamAuditRules;
import java.util.Optional;

/**
 * Handles {@link RetrieveAuditRuleChoices}: the team space's own
 * {@code .foundry/rules/audit.yaml}, read again at each call (nothing cached),
 * none when it has none (§11 Isolation).
 */
public final class RetrieveAuditRuleChoicesHandler {
   private final TeamAuditRules rules;

   public RetrieveAuditRuleChoicesHandler(TeamAuditRules rules) {
      this.rules = rules;
   }

   public Optional<AuditRuleChoices> handle(RetrieveAuditRuleChoices query) {
      return rules.read(query.teamSpaceId());
   }
}
