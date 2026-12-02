package io.github.qa.foundry.application.proposal.api;

/**
 * Published record: one value of a submitted item, its path, its JSON text and
 * its origin ({@code contract}, {@code generators.format v1}).
 */
public record ValueDraft(String path, String value, String origin) {
}
