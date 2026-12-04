package io.github.qa.foundry.domain.design;

/**
 * Where a lifecycle starts (E3.5): an operation other than {@code GET}, without
 * path parameter, whose named example answers that state ({@code POST /orders}
 * creates an order {@code PENDING}).
 */
public record LifecycleStart(String state, WorkflowOperation operation) {
}
