package io.github.qa.foundry.domain.contract;

/**
 * One explained finding of an audit (E1.9): the rule it cites, with its version
 * and level, and what that rule saw.
 */
public record Finding(RuleCitation citation, Observation observation) {
   public RuleLevel level() {
      return citation.level();
   }
}
