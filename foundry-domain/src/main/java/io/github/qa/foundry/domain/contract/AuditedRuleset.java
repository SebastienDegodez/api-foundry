package io.github.qa.foundry.domain.contract;

/**
 * The ruleset an audit ran (E1.9, E1.18): its identity ({@code foundry v1},
 * {@code payments-team v3}) and the rules the team disabled in it.
 */
public record AuditedRuleset(RuleIdentity identity, DisabledRules disabled) {
   /** The ruleset as a report cites it: {@code payments-team v3}. */
   public String text() {
      return identity.text();
   }
}
