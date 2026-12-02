package io.github.qa.foundry.domain.proposal;

/**
 * The title and body of a pull request description as a person wrote them
 * (E1.10).
 */
public record PullRequestText(String title, String body) {
}
