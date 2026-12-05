package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.DisabledAlgorithms;

/**
 * Handles {@link RetrieveDisabledAlgorithms} from the team space's own folder,
 * read again on every call (§11 Isolation): the list under its key
 * {@code disabledAlgorithms}. A configuration that names none, or that cannot
 * be read, switches nothing off: a team that wrote nothing keeps every
 * algorithm (E1.12).
 */
public final class RetrieveDisabledAlgorithmsHandler {
   private final TeamFolder teamFolder;

   public RetrieveDisabledAlgorithmsHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public DisabledAlgorithms handle(RetrieveDisabledAlgorithms query) {
      return teamFolder.disabledAlgorithms(query.teamSpaceId());
   }
}
