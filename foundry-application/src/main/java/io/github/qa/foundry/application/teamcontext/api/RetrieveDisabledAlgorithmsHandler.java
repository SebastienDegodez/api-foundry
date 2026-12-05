package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import java.io.UncheckedIOException;
import java.util.List;

/**
 * Handles {@link RetrieveDisabledAlgorithms} from the team space's own
 * {@code config.yaml}, read again on every call (§11 Isolation): the list under
 * its key {@code disabledAlgorithms}. A configuration that names none, or that
 * cannot be read, switches nothing off: a team that wrote nothing keeps every
 * algorithm (E1.12).
 */
public final class RetrieveDisabledAlgorithmsHandler {
   private final TeamFolderFiles files;

   public RetrieveDisabledAlgorithmsHandler(TeamFolderFiles files) {
      this.files = files;
   }

   public List<String> handle(RetrieveDisabledAlgorithms query) {
      try {
         return new ConfigurationText(files.configurationText(query.teamSpaceId()).orElse("")).disabledAlgorithms();
      } catch (UncheckedIOException unreadable) {
         return List.of();
      }
   }
}
