package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** The confidence threshold of the team, as the person typed it (E5.3). */
public record ConfidenceThresholdEdit(String threshold) implements TeamFolderEdit {
   @Override
   public TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) {
      return revise.confidenceThreshold(teamSpaceId, threshold);
   }
}
