package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import java.io.UncheckedIOException;

/**
 * Handles {@link RetrieveAutomaticAcceptance} from the team space's own
 * {@code config.yaml}, read again on every call (§11 Isolation): the threshold
 * as {@link RetrieveConfidenceThresholdHandler} reads it, and the key
 * {@code autoAccept}; a file that cannot be read allows nothing.
 */
public final class RetrieveAutomaticAcceptanceHandler {
   private final TeamFolderFiles files;

   public RetrieveAutomaticAcceptanceHandler(TeamFolderFiles files) {
      this.files = files;
   }

   public AutomaticAcceptanceSetting handle(RetrieveAutomaticAcceptance query) {
      ConfidenceThresholdSetting threshold = new RetrieveConfidenceThresholdHandler(files)
            .handle(new RetrieveConfidenceThreshold(query.teamSpaceId()));
      return new AutomaticAcceptanceSetting(threshold, allowed(query));
   }

   private boolean allowed(RetrieveAutomaticAcceptance query) {
      try {
         return files.configurationText(query.teamSpaceId()).map(ConfigurationText::new)
               .filter(ConfigurationText::allowsAutomaticAcceptance).isPresent();
      } catch (UncheckedIOException unreadable) {
         return false;
      }
   }
}
