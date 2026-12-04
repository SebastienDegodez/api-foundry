package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * One divergence of an API: its operation, as the contract writes it, and its
 * key, the place and the rule that found it (E2.9).
 */
public record DivergencePoint(OperationKey operation, DivergenceKey key) {
}
