package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.query.PullRequestDescription;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;
import java.net.URI;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.Locale;
import java.util.stream.Collectors;

/**
 * A pull request description as JSON: its language tag, title and Markdown
 * body, written with the message file of the team space's language. Paths and
 * the API name are copied as they are, never translated. The changes are
 * grouped by severity, each breaking change linked to its review on Foundry's
 * web page (E1.20); once a person edited the description, their text is shown
 * as they wrote it (E1.10).
 */
public record PullRequestDescriptionView(String language, String title, String body, boolean edited) {

   static PullRequestDescriptionView of(PullRequestDescription description, String proposalId, URI reviewPage) {
      Language language = description.language();
      return description.edited()
            .map(text -> new PullRequestDescriptionView(language.tag(), text.title(), text.body(), true))
            .orElseGet(() -> written(description, proposalId, reviewPage));
   }

   private static PullRequestDescriptionView written(PullRequestDescription description, String proposalId,
         URI reviewPage) {
      Language language = description.language();
      String api = description.subject().api().displayName();
      String files = description.filePaths().stream().map(path -> "- `" + path + "`").collect(Collectors.joining("\n"));
      String groups = description.groups().stream().map(group -> "\n## "
            + Messages.text(language, "pr.group." + group.severity().name().toLowerCase(Locale.ROOT),
                  group.changes().size())
            + "\n\n"
            + group.changes().stream().map(change -> "- " + change(change, group.severity(), proposalId, reviewPage))
                  .collect(Collectors.joining("\n"))
            + "\n").collect(Collectors.joining());
      String body = Messages.text(language, "pr.summary", description.itemCount(), api) + "\n\n## "
            + Messages.text(language, "pr.files") + "\n\n" + files + "\n" + groups;
      return new PullRequestDescriptionView(language.tag(), Messages.text(language, "pr.title", api), body, false);
   }

   /**
    * A change as a line of the description; a breaking change links to its review:
    * the web page opens the proposal and shows that item.
    */
   private static String change(ReviewItemKey key, Severity severity, String proposalId, URI reviewPage) {
      String name = key.operation().value() + " · " + key.itemName().value();
      if (severity != Severity.BREAKING) {
         return name;
      }
      return "[" + name + "](" + reviewPage + "?proposal=" + encoded(proposalId) + "#"
            + encoded(key.operation().value() + " " + key.itemName().value()) + ")";
   }

   private static String encoded(String text) {
      return URLEncoder.encode(text, StandardCharsets.UTF_8).replace("+", "%20");
   }
}
