package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * An edit of a team space's folder a person wants to open as a pull request
 * (E5.3): a dictionary, the confidence threshold, or a learned value promoted
 * into the memory (E4.2), or a value observed in traffic added to its
 * dictionary (E4.7). Team context revises it.
 */
public sealed interface TeamFolderEdit
      permits DictionaryEdit, ConfidenceThresholdEdit, MemoryPromotion, DictionaryAddition {
   TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId);
}
