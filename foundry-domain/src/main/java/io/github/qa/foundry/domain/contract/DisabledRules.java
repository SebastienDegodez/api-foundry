package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * The rules a team disabled in a ruleset (E1.18): the audit says how many, so
 * that nobody reads « no finding » as « no defect ».
 */
public record DisabledRules(List<RuleIdentity> values) {
   public DisabledRules {
      values = List.copyOf(values);
   }

   public static DisabledRules none() {
      return new DisabledRules(List.of());
   }

   public int count() {
      return values.size();
   }
}
