package io.github.qa.foundry.domain.design;

/** The inputs a step takes from earlier steps and its success criteria. */
public record StepWiring(ChainedInputs inputs, StepCriteria criteria) {
}
