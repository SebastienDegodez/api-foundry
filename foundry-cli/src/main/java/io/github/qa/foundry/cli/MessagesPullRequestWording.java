package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.proposal.port.PullRequestWording;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;
import java.util.Locale;

/**
 * The words of a pull request description, read from the message file of the
 * team space's language (E1.21): the checks of E1.10 read that text too.
 */
final class MessagesPullRequestWording implements PullRequestWording {
   @Override
   public String title(Language language, String api) {
      return new Messages(language).text("pr.title", api);
   }

   @Override
   public String summary(Language language, int examples, String api) {
      return new Messages(language).text("pr.summary", examples, api);
   }

   @Override
   public String filesHeading(Language language) {
      return new Messages(language).text("pr.files");
   }

   @Override
   public String groupHeading(Language language, Severity severity, int changes) {
      return new Messages(language).text("pr.group." + severity.name().toLowerCase(Locale.ROOT), changes);
   }

   @Override
   public String truncated(Language language) {
      return new Messages(language).text("pr.truncated");
   }
}
