package io.github.qa.foundry.application.proposal.api;

/**
 * Published record: what a check found, its reason ({@code UnknownProperty}),
 * the file's path and the detail ({@code comment}).
 */
public record CheckIssue(String reason, String path, String detail) {
}
