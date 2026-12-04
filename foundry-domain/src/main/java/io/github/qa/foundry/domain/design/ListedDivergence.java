package io.github.qa.foundry.domain.design;

/**
 * One divergence listed: where it is, the rule that found it, its tally (E2.9).
 */
public record ListedDivergence(DivergenceKey key, DivergenceTally tally) {
}
