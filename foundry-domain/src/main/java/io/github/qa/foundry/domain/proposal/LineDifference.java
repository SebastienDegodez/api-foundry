package io.github.qa.foundry.domain.proposal;

/** One line of a difference: how it changes, and its text (E5.3). */
public record LineDifference(LineChange change, String text) {
}
