package io.github.qa.foundry.domain.design;

/**
 * What a step of an existing Arazzo is given: an example of its operation, or
 * the flag that says why none can be (E3.8).
 */
public sealed interface StepOutcome permits GivenExample, FlaggedStep {
}
