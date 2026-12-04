package io.github.qa.foundry.domain.design;

/**
 * A step of an existing Arazzo, its rank from 1 and its {@code stepId}, and
 * what it is given.
 */
public record CompletedStep(StepHeading heading, StepOutcome outcome) {
}
