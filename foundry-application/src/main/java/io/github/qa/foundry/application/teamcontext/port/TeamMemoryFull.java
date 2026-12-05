package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Refusal: the team space's discards hold as many bytes as its memory keeps, so
 * one more discard is refused rather than another one forgotten (E4.2, §11
 * Audit); names the team space. An administrator makes room in its journal.
 */
public final class TeamMemoryFull extends RuntimeException {
   private final transient TeamSpaceId teamSpaceId;

   public TeamMemoryFull(TeamSpaceId teamSpaceId) {
      super("TeamMemoryFull");
      this.teamSpaceId = teamSpaceId;
   }

   public TeamSpaceId teamSpaceId() {
      return teamSpaceId;
   }
}
