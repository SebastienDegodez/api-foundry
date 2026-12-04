package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * A learned value a person promotes into {@code .foundry/memory/} by a pull
 * request (E4.2): its field and its value, as the team memory proposes them.
 */
public record MemoryPromotion(String field, String value) implements TeamFolderEdit {
   @Override
   public TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) {
      return revise.memory(teamSpaceId, field, value);
   }
}
