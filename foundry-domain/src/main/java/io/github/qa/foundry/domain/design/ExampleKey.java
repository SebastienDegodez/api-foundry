package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Identifies an example: its operation and its name, unique within the
 * operation.
 */
public record ExampleKey(OperationKey operation, ExampleName name) {
}
