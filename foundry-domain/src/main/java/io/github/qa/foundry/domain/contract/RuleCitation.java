package io.github.qa.foundry.domain.contract;

/**
 * What a finding cites (E1.9): the rule, with its version and family, and the
 * level it is reported at.
 */
public record RuleCitation(RuleDescriptor rule, RuleLevel level) {
}
