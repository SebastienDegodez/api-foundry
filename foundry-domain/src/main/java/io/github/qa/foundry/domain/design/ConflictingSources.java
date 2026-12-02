package io.github.qa.foundry.domain.design;

/**
 * The two sources that declare the same algorithm in the same version, in
 * declaration order (PRD §8).
 */
public record ConflictingSources(AlgorithmSource first, AlgorithmSource second) {
}
