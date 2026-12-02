package io.github.qa.foundry.domain.proposal;

/** What a person decides on an item, and why (E1.13). */
public record Verdict(Decision decision, DecisionReason reason) {
}
