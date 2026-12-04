package io.github.qa.foundry.domain.design;

/** A sequence of operations and the sessions that follow it. */
public record ObservedSequence(OperationSequence steps, SessionTally tally) {
}
