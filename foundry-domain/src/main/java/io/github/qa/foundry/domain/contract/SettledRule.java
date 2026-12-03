package io.github.qa.foundry.domain.contract;

import java.util.List;

/** One rule of a ruleset with the setting the team gave it (E1.18). */
public record SettledRule(AuditRule rule, RuleSetting setting) {
   /** Its findings on this contract, at its level; none when disabled. */
   public List<Finding> audit(ContractOutline contract) {
      return setting.level().stream().flatMap(level -> rule.observe(contract).stream()
            .map(observation -> new Finding(new RuleCitation(rule.descriptor(), level), observation))).toList();
   }

   public boolean disabled() {
      return setting == RuleSetting.DISABLED;
   }
}
