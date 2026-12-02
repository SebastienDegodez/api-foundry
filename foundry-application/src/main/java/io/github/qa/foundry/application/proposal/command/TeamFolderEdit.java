package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * An edit of a team space's folder a person wants to open as a pull request
 * (E5.3): a dictionary or the confidence threshold. Team context revises it.
 */
public sealed interface TeamFolderEdit permits DictionaryEdit, ConfidenceThresholdEdit {
   TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId);
}
