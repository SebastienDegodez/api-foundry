package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * One operation of the contract, by its key ({@code GET /orders/{orderId}}),
 * and what a workflow step needs of it.
 */
public record WorkflowOperation(OperationKey key, OperationFacts facts) {
}
