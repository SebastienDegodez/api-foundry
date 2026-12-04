package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * An identifier one step gives the next: the operation of the step that
 * produces it and that of the step that consumes it.
 */
public record StepChain(OperationKey producer, OperationKey consumer) {
}
