package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.query.PullRequestDescription;

/**
 * A pull request description as JSON: its language tag, title and Markdown body
 * (E1.10, E1.20, E1.21). The core writes the text; a person's edited text or
 * the one frozen at approval is shown as it is.
 */
public record PullRequestDescriptionView(String language, String title, String body, boolean edited) {

   static PullRequestDescriptionView of(PullRequestDescription description) {
      return new PullRequestDescriptionView(description.language().tag(), description.text().title().value(),
            description.text().body().value(), description.edited());
   }
}
