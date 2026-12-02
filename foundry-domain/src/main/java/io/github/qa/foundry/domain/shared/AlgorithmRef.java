package io.github.qa.foundry.domain.shared;

/**
 * A versioned algorithm of the catalogue, written {@code boundary.values v1}
 * (E1.12, PRD §8).
 */
public record AlgorithmRef(String id, int version) {
}
