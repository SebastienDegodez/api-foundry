package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Identifies an example: its operation and its name, unique within the
 * operation. Each technique prefixes the names of its examples
 * ({@code nominal}, {@code declared-error-404},
 * {@code negative-format-customer.email}, {@code boundary.values price 0.00}).
 */
public record ExampleKey(OperationKey operation, ExampleName name) {
}
