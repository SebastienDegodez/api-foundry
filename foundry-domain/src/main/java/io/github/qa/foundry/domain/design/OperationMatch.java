package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/** The operation an observed call belongs to, and its path values. */
public record OperationMatch(OperationKey operation, PathValues values) {
}
