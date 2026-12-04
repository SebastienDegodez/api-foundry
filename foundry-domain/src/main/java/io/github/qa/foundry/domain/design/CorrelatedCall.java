package io.github.qa.foundry.domain.design;

/**
 * An observed call as the journeys read it: its method and path, and what
 * correlates it (E3.1, §14 H9).
 */
public record CorrelatedCall(CallTarget target, CallMarks marks) {
}
