package io.github.qa.foundry.domain.design;

/**
 * What a measure reads besides the contract and its calls: the paths of the
 * team space ({@link PathReading}) and the query parameters that carry a
 * credential, never listed (E2.17, §11 Données).
 */
public record CoverageReading(PathReading paths, HiddenParameters hidden) {
}
