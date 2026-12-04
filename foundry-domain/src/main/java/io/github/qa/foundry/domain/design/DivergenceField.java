package io.github.qa.foundry.domain.design;

/**
 * The field a divergence is about: its location and its path,
 * {@code customer.email} in a body, {@code x-request-id} among headers, empty
 * for a status.
 */
public record DivergenceField(DivergenceLocation location, String path) {
}
