package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person opens the pull request of an edit of their team folder onto
 * a base branch of a repository their team space allows (E5.3, E1.5).
 */
public record OpenTeamFolderPullRequest(TeamSpaceId teamSpaceId, TeamFolderEdit edit, Reviewer author,
      RepositoryBranch base) {
}
