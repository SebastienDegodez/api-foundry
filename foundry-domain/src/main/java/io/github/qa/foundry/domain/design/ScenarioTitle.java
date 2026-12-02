package io.github.qa.foundry.domain.design;

/**
 * A scenario's stable reference, and its name as the feature file writes it
 * (E1.3).
 */
public record ScenarioTitle(ScenarioReference reference, String name) {
}
