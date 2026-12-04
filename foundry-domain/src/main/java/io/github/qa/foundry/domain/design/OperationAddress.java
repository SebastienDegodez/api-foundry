package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * How a step names and calls an operation: its {@code operationId}, if the
 * contract gives one, and the parameters it declares.
 */
public record OperationAddress(Optional<String> identifier, DeclaredParameters parameters) {
}
