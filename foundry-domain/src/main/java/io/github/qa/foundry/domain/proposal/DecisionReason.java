package io.github.qa.foundry.domain.proposal;

/**
 * The reason a person gives for a decision, as they wrote it; empty when they
 * give none (E1.13).
 */
public record DecisionReason(String text) {
}
