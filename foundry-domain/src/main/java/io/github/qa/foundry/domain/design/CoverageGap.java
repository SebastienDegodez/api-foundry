package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * A field (empty for the whole operation) a technique could not cover, and why.
 */
public record CoverageGap(OperationKey operation, String field, ExampleLabel label, GapReason reason) {
}
