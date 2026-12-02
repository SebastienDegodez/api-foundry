package io.github.qa.foundry.domain.proposal;

/**
 * What the producer of a review item reports about one of its values: its path
 * and a reason ({@code NoRequiredField}); the entry point picks the text.
 */
public record ItemNote(String path, String reason) {
}
