package io.github.qa.foundry.domain.design;

/**
 * What a grounded step calls: its id and its operation with the chosen example.
 */
public record StepCall(StepId id, ChosenExample example) {
}
