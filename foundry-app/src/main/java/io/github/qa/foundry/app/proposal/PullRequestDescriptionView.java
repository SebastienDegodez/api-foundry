package io.github.qa.foundry.app.proposal;

/**
 * A pull request description as JSON: its language tag, title and Markdown
 * body, written with the message file of the team space's language.
 */
public record PullRequestDescriptionView(String language, String title, String body) {
}
