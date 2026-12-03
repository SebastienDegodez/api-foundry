package io.github.qa.foundry.domain.contract;

/** What an audit rule is: its versioned identity and its family (E1.9). */
public record RuleDescriptor(RuleIdentity identity, RuleFamily family) {
}
