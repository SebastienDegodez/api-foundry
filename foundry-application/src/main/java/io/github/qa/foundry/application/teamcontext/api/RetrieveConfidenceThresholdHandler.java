package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThreshold;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThresholdInvalid;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;

/**
 * Handles {@link RetrieveConfidenceThreshold} from the team space's own
 * {@code config.yaml}, read again on every call (§11 Isolation): its key
 * {@code confidenceThreshold}; the default {@code 0.80} when the key or the
 * file is absent, and when the value is not a threshold, which the Context
 * screen shows to be fixed (E5.3): a review never fails on it.
 */
public final class RetrieveConfidenceThresholdHandler {
   private final TeamFolderFiles files;

   public RetrieveConfidenceThresholdHandler(TeamFolderFiles files) {
      this.files = files;
   }

   public ConfidenceThreshold handle(RetrieveConfidenceThreshold query) {
      ConfigurationText configuration = new ConfigurationText(files.configurationText(query.teamSpaceId()).orElse(""));
      try {
         return configuration.threshold();
      } catch (ConfidenceThresholdInvalid invalid) {
         return ConfidenceThreshold.unset();
      }
   }
}
