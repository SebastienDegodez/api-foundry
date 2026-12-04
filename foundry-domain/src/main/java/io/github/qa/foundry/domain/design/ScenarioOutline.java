package io.github.qa.foundry.domain.design;

/**
 * What a scenario runs (E1.3): its step texts, its background's apart, and the
 * rows of its {@code Examples} tables.
 */
public record ScenarioOutline(ScenarioSteps steps, ScenarioRows rows) {
}
