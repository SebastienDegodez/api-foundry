package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.PullRequestWording;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.PullRequestBody;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.PullRequestTitle;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Collectors;

/**
 * Writes the pull request text of a description in Markdown (E1.10, E1.20): the
 * summary, the files, then the changes grouped by severity, each breaking
 * change linked to its review. What a producer named (paths, operations, item
 * names) is escaped, a mention ({@code @team}) included, and kept on one line,
 * so it can neither open a link nor a heading. Foundry's text keeps to GitHub's
 * limits: a title or body too long for them is cut, and the body says so.
 */
final class PullRequestMarkdown {
   /**
    * The signs Markdown reads, but an underscore inside a word ({@code SOLD_OUT},
    * {@code order_id}): GitHub never reads it as emphasis, so it stays as the
    * producer wrote it.
    */
   private static final Pattern MARKDOWN = Pattern
         .compile("[\\\\`*\\[\\]#<>!|~@]|(?<![\\p{Alnum}])_|_(?![\\p{Alnum}])");
   private static final Pattern LINE_BREAK = Pattern.compile("\\R");
   private static final String ELLIPSIS = "…";

   private final PullRequestWording wording;
   private final ReviewPage reviewPage;

   PullRequestMarkdown(PullRequestWording wording, ReviewPage reviewPage) {
      this.wording = wording;
      this.reviewPage = reviewPage;
   }

   PullRequestText write(ProposalId proposal, PullRequestDescription.Content content, Language language) {
      String api = content.subject().api().displayName();
      String files = content.filePaths().stream().map(path -> "- " + code(path)).collect(Collectors.joining("\n"));
      String groups = content.groups().stream().map(group -> group(proposal, group, language))
            .collect(Collectors.joining());
      String body = escaped(wording.summary(language, content.itemCount(), api)) + "\n\n## "
            + escaped(wording.filesHeading(language)) + "\n\n" + files + "\n" + groups;
      return new PullRequestText(fittedTitle(oneLine(wording.title(language, api))), fittedBody(body, language));
   }

   /** A title cut to GitHub's limit, its cut marked with an ellipsis. */
   private static String fittedTitle(String title) {
      if (title.length() <= PullRequestTitle.LIMIT) {
         return title;
      }
      return whole(title, PullRequestTitle.LIMIT - ELLIPSIS.length()) + ELLIPSIS;
   }

   /**
    * A body cut after its last whole line that fits GitHub's limit, then a note
    * that the review page shows every change.
    */
   private String fittedBody(String body, Language language) {
      if (body.length() <= PullRequestBody.LIMIT) {
         return body;
      }
      String note = "\n\n" + escaped(wording.truncated(language)) + "\n";
      String kept = body.substring(0, PullRequestBody.LIMIT - note.length());
      return kept.substring(0, kept.lastIndexOf('\n')) + note;
   }

   /** The first characters of a text, never splitting a character in two. */
   private static String whole(String text, int length) {
      if (Character.isHighSurrogate(text.charAt(length - 1))) {
         return text.substring(0, length - 1);
      }
      return text.substring(0, length);
   }

   private String group(ProposalId proposal, PullRequestDescription.SeverityGroup group, Language language) {
      return "\n## " + escaped(wording.groupHeading(language, group.severity(), group.changes().size())) + "\n\n"
            + group.changes().stream().map(change -> "- " + change(proposal, change, group.severity()))
                  .collect(Collectors.joining("\n"))
            + "\n";
   }

   /**
    * A change as a line; a breaking change links to its review on the web page.
    */
   private String change(ProposalId proposal, ReviewItemKey key, Severity severity) {
      String name = escaped(key.operation().value()) + " · " + escaped(key.itemName().value());
      if (severity != Severity.BREAKING) {
         return name;
      }
      return "[" + name + "](" + reviewPage.linkTo(proposal, key) + ")";
   }

   /** Text a reader sees as written: Markdown signs escaped, on one line. */
   static String escaped(String text) {
      return MARKDOWN.matcher(oneLine(text)).replaceAll(sign -> Matcher.quoteReplacement("\\" + sign.group()));
   }

   /** A code span that no backtick in the text can close early. */
   static String code(String text) {
      String line = oneLine(text);
      int longest = List.of(line.split("[^`]+", -1)).stream().mapToInt(String::length).max().orElse(0);
      String fence = "`".repeat(longest + 1);
      String padding = line.startsWith("`") || line.endsWith("`") ? " " : "";
      return fence + padding + line + padding + fence;
   }

   private static String oneLine(String text) {
      return LINE_BREAK.matcher(text).replaceAll(" ");
   }
}
