package io.github.qa.foundry.domain.proposal;

/**
 * A value of a review item as JSON text, and its origin ({@code contract},
 * {@code generators.format v1}) (E1.8).
 */
public record SourcedValue(String value, String origin) {
}
