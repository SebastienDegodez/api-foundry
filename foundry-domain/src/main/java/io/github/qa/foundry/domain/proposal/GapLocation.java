package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Where a coverage gap is: the operation, and the field (empty for the whole
 * operation).
 */
public record GapLocation(OperationKey operation, String field) {
}
