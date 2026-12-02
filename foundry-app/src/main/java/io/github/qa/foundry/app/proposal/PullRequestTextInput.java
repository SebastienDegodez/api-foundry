package io.github.qa.foundry.app.proposal;

/** The title and body of a pull request description a person wrote, as JSON. */
public record PullRequestTextInput(String title, String body) {
}
