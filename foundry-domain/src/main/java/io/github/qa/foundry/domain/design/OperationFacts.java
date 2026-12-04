package io.github.qa.foundry.domain.design;

/** How a step calls an operation, and what the operation answers. */
public record OperationFacts(OperationAddress address, OperationBehaviour behaviour) {
}
