package io.github.qa.foundry.domain.proposal;

/**
 * One value of a review item and where it came from (E1.8): its path in the
 * example ({@code response.body.price}), the value as JSON text and its origin
 * ({@code contract}, {@code generators.format v1}).
 */
public record ValueProvenance(String path, String value, String origin) {
}
