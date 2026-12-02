package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * A reference the reader could not resolve, as written, with the operation
 * where it appears.
 */
public record UnresolvedReference(String reference, OperationKey operation) {
}
