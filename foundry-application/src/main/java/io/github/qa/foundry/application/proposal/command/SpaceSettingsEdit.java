package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/**
 * The settings of the Settings screen a person changed (PRD §19, §10): the pull
 * request language and the retention of the team space's traffic, as typed,
 * each absent when left as it was.
 */
public record SpaceSettingsEdit(String language, String retentionDays) implements TeamFolderEdit {
   @Override
   public TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) {
      return revise.spaceSettings(teamSpaceId, Optional.ofNullable(language), Optional.ofNullable(retentionDays));
   }
}
