package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.OwaspCategory;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.Ruleset;

/**
 * Handles {@link ListAuditRules}: the rules of the caller's team ruleset (§11
 * Isolation), each with the setting the team gave it (E1.18).
 */
public final class ListAuditRulesHandler {
   private final TeamRulesets rulesets;

   public ListAuditRulesHandler(TeamRulesets rulesets) {
      this.rulesets = rulesets;
   }

   public AuditRuleList handle(ListAuditRules query) {
      Ruleset ruleset = rulesets.of(query.teamSpaceId());
      return new AuditRuleList(ruleset.identity().text(), ruleset.rules().values().stream().map(settled -> {
         RuleIdentity identity = settled.rule().descriptor().identity();
         return new AuditRuleList.AuditRuleRow(identity.id(), identity.version(),
               settled.rule().descriptor().family().identifier(), settled.setting().identifier(),
               settled.rule().category().map(OwaspCategory::identifier).orElse(""));
      }).toList());
   }
}
