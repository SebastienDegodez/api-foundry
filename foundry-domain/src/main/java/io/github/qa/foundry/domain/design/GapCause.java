package io.github.qa.foundry.domain.design;

/**
 * What caused a coverage gap: the technique that tried, and why it could not
 * cover.
 */
public record GapCause(ExampleLabel label, GapReason reason) {
}
