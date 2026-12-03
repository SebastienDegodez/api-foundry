package io.github.qa.foundry.domain.design;

/** The request of an observed call: its target and what it sends. */
public record ObservedRequest(CallTarget target, ObservedInput input) {
}
