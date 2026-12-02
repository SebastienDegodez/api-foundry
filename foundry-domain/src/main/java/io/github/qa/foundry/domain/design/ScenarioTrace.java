package io.github.qa.foundry.domain.design;

/**
 * The scenario an example comes from and how it was linked: the traceability
 * requirement → example (E1.3).
 */
public record ScenarioTrace(ScenarioReference reference, LinkOrigin link) {
}
