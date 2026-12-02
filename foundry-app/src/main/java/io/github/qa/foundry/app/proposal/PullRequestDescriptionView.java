package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.query.PullRequestDescription;
import io.github.qa.foundry.domain.shared.Language;
import java.util.stream.Collectors;

/**
 * A pull request description as JSON: its language tag, title and Markdown
 * body, written with the message file of the team space's language. Paths and
 * the API name are copied as they are, never translated.
 */
public record PullRequestDescriptionView(String language, String title, String body) {

   static PullRequestDescriptionView of(PullRequestDescription description) {
      Language language = description.language();
      String api = description.subject().api().displayName();
      String files = description.filePaths().stream().map(path -> "- `" + path + "`").collect(Collectors.joining("\n"));
      String body = Messages.text(language, "pr.summary", description.itemCount(), api) + "\n\n## "
            + Messages.text(language, "pr.files") + "\n\n" + files + "\n";
      return new PullRequestDescriptionView(language.tag(), Messages.text(language, "pr.title", api), body);
   }
}
