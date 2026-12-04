package io.github.qa.foundry.application.teamcontext.api;

/**
 * Published record: a value discarded for good for a field, as text (E4.2,
 * E4.7).
 */
public record DiscardedValue(String field, String value) {
}
