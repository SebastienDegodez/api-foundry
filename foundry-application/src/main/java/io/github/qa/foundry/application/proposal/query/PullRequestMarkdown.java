package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.PullRequestWording;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.PullRequestText;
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
 * names) is escaped and kept on one line, so it can neither open a link nor a
 * heading.
 */
final class PullRequestMarkdown {
   private static final Pattern MARKDOWN = Pattern.compile("[\\\\`*_\\[\\]#<>!|~]");
   private static final Pattern LINE_BREAK = Pattern.compile("\\R");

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
      return new PullRequestText(oneLine(wording.title(language, api)), body);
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
