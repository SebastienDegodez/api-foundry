package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * A versioned set of audit rules, run in order over a contract (E1.9). The
 * built-in ruleset {@code foundry v1} holds one rule per family at its default
 * level; a team's ruleset ({@code payments-team v3}) holds the same rules, the
 * security rules when the team turns them on, each at the level the team sets:
 * error, warning or disabled (E1.18). The rules stay unchanged.
 */
public final class Ruleset {
   private static final RuleIdentity FOUNDRY = new RuleIdentity("foundry", 1);

   private final RuleIdentity identity;
   private final SettledRules rules;

   public Ruleset(RuleIdentity identity, SettledRules rules) {
      this.identity = identity;
      this.rules = rules;
   }

   /** These rules, each at its own level. */
   public Ruleset(RuleIdentity identity, List<AuditRule> rules) {
      this(identity,
            new SettledRules(rules.stream().map(rule -> new SettledRule(rule, RuleSetting.of(rule.level()))).toList()));
   }

   /** {@code foundry v1}: validity, error responses, examples, naming. */
   public static Ruleset foundry() {
      return new Ruleset(FOUNDRY, RuleGroup.FOUNDRY.rules());
   }

   /** A team's ruleset: the rules of its groups, at the settings it chose. */
   public static Ruleset of(RuleIdentity identity, RuleChoices choices) {
      return new Ruleset(identity, new SettledRules(choices.groups().rules().stream()
            .map(rule -> new SettledRule(rule, choices.settings().of(rule))).toList()));
   }

   public RuleIdentity identity() {
      return identity;
   }

   /** Its rules, each with its setting, in ruleset order. */
   public SettledRules rules() {
      return rules;
   }

   /** The findings of its rules on this contract, in ruleset order. */
   public AuditReport audit(ContractOutline contract) {
      return new AuditReport(new AuditedRuleset(identity, rules.disabled()), rules.audit(contract));
   }
}
