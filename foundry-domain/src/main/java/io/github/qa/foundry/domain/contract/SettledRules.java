package io.github.qa.foundry.domain.contract;

import java.util.List;

/** The rules of one ruleset, in order, each with its setting (E1.18). */
public record SettledRules(List<SettledRule> values) {
   public SettledRules {
      values = List.copyOf(values);
   }

   /** The findings of the rules that are not disabled, in ruleset order. */
   public Findings audit(ContractOutline contract) {
      return new Findings(values.stream().flatMap(rule -> rule.audit(contract).stream()).toList());
   }

   /** The rules the team disabled, in ruleset order. */
   public DisabledRules disabled() {
      return new DisabledRules(
            values.stream().filter(SettledRule::disabled).map(rule -> rule.rule().descriptor().identity()).toList());
   }
}
