package io.github.qa.foundry.domain.contract;

import java.util.Map;
import java.util.Optional;

/**
 * The settings a team gives some audit rules, by rule identifier
 * ({@code audit.naming: disabled}) (E1.18), a first-class collection.
 */
public record RuleSettings(Map<String, RuleSetting> values) {
   public RuleSettings {
      values = Map.copyOf(values);
   }

   /** The team's setting of this rule, its own level when the team sets none. */
   public RuleSetting of(AuditRule rule) {
      return Optional.ofNullable(values.get(rule.descriptor().identity().id()))
            .orElseGet(() -> RuleSetting.of(rule.level()));
   }
}
