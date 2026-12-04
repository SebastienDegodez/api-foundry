package io.github.qa.foundry.domain.design;

/** A step of a scenario and what the contract made of it. */
public record ComposedStep(StepHeading heading, StepVerdict verdict) {
}
