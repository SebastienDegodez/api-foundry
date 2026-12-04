package io.github.qa.foundry.domain.design;

/** One value a divergence names, as JSON, and the calls that gave it (E2.9). */
public record ValueCount(String value, int calls) {
}
