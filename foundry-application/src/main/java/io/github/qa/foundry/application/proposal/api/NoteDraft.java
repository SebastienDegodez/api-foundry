package io.github.qa.foundry.application.proposal.api;

/**
 * Published record: what the producer reports about one value of a submitted
 * item, its path and a reason ({@code NoRequiredField}).
 */
public record NoteDraft(String path, String reason) {
}
