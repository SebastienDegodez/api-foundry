package io.github.qa.foundry.domain.design;

/**
 * A transition the named examples of the contract describe, and the operation
 * that makes it (E3.5): {@code POST /orders/{orderId}/payments} moves an order
 * from {@code PENDING} to {@code PAID}.
 */
public record DescribedTransition(StateTransition transition, WorkflowOperation operation) {
}
