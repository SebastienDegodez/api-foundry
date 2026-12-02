package io.github.qa.foundry.domain.proposal;

/**
 * The title and body of a pull request description (E1.10): as a person wrote
 * them, or as Foundry wrote them when nobody edited them.
 */
public record PullRequestText(PullRequestTitle title, PullRequestBody body) {
   public PullRequestText(String title, String body) {
      this(new PullRequestTitle(title), new PullRequestBody(body));
   }
}
