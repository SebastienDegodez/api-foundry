package io.github.qa.foundry.application.proposal.api;

/**
 * Published record: a file submitted for review, its repository path and
 * content.
 */
public record SubmittedFile(String path, String content) {
}
