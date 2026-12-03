package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * A versioned set of audit rules, run in order over a contract (E1.9). The
 * built-in ruleset {@code foundry v1} holds one rule per family at its default
 * level; a team's levels (E1.18) build another ruleset from the same rules.
 */
public final class Ruleset {
   private final RuleIdentity identity;
   private final List<AuditRule> rules;

   public Ruleset(RuleIdentity identity, List<AuditRule> rules) {
      this.identity = identity;
      this.rules = List.copyOf(rules);
   }

   /** {@code foundry v1}: validity, error responses, examples, naming. */
   public static Ruleset foundry() {
      return new Ruleset(new RuleIdentity("foundry", 1),
            List.of(new ReferencesRule(), new ErrorResponsesRule(), new ExamplesRule(), new NamingRule()));
   }

   public RuleIdentity identity() {
      return identity;
   }

   /** The findings of its rules on this contract, in ruleset order. */
   public AuditReport audit(ContractOutline contract) {
      return new AuditReport(identity,
            new Findings(rules.stream()
                  .flatMap(rule -> rule.observe(contract).stream().map(
                        observation -> new Finding(new RuleCitation(rule.descriptor(), rule.level()), observation)))
                  .toList()));
   }
}
