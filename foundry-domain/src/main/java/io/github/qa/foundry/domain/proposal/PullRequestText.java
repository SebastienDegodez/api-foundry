package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/**
 * The title and body of a pull request description as a person wrote them
 * (E1.10): a title, never blank, and a body, empty when none is given.
 */
public record PullRequestText(String title, String body) {
   public PullRequestText {
      if (title == null || title.isBlank()) {
         throw new PullRequestTitleMissing();
      }
      body = Objects.requireNonNullElse(body, "");
   }
}
