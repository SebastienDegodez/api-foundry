package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThresholdInvalid;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import java.io.IOException;
import java.io.UncheckedIOException;

/**
 * Handles {@link RetrieveConfidenceThreshold} from the team space's own
 * {@code config.yaml}, read again on every call (§11 Isolation): its key
 * {@code confidenceThreshold}, the default 0.80 when the key or the file is
 * absent. A value that is not a threshold, or a file that cannot be read (an
 * I/O error, text that is not UTF-8, a link out of the team space), gives the
 * default marked not valid: the Context screen shows it to be fixed (E5.3) and
 * a review never fails on it.
 */
public final class RetrieveConfidenceThresholdHandler {
   private final TeamFolderFiles files;

   public RetrieveConfidenceThresholdHandler(TeamFolderFiles files) {
      this.files = files;
   }

   public ConfidenceThresholdSetting handle(RetrieveConfidenceThreshold query) {
      try {
         requireReadable(query);
         ConfigurationText configuration = new ConfigurationText(
               files.configurationText(query.teamSpaceId()).orElse(""));
         return ConfidenceThresholdSetting.written(configuration.threshold());
      } catch (ConfidenceThresholdInvalid | UncheckedIOException unreadable) {
         return ConfidenceThresholdSetting.invalid();
      }
   }

   private void requireReadable(RetrieveConfidenceThreshold query) {
      if (files.configurationUnreadable(query.teamSpaceId())) {
         throw new UncheckedIOException(new IOException("config.yaml is not UTF-8 text of the team space"));
      }
   }
}
