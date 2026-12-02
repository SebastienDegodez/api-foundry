package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.port.PullRequestWording;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;
import java.util.Locale;

/**
 * The words of a pull request description, read from the message file of the
 * team space's language (E1.21).
 */
public final class MessagesPullRequestWording implements PullRequestWording {
   @Override
   public String title(Language language, String api) {
      return Messages.text(language, "pr.title", api);
   }

   @Override
   public String summary(Language language, int examples, String api) {
      return Messages.text(language, "pr.summary", examples, api);
   }

   @Override
   public String filesHeading(Language language) {
      return Messages.text(language, "pr.files");
   }

   @Override
   public String groupHeading(Language language, Severity severity, int changes) {
      return Messages.text(language, "pr.group." + severity.name().toLowerCase(Locale.ROOT), changes);
   }

   @Override
   public String truncated(Language language) {
      return Messages.text(language, "pr.truncated");
   }
}
