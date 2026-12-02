package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.command.TeamFolderEdit;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the pull request an edit of the team folder would open (E5.3); nothing
 * is written.
 */
public record PreviewTeamFolderChange(TeamSpaceId teamSpaceId, TeamFolderEdit edit, Reviewer author) {
}
