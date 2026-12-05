package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * An edit of a team space's folder a person wants to open as a pull request
 * (E5.3): a dictionary, the confidence threshold, or a learned value promoted
 * into the memory (E4.2), or a value observed in traffic added to its
 * dictionary (E4.7). Team context revises it.
 */
public sealed interface TeamFolderEdit
      permits DictionaryEdit, ConfidenceThresholdEdit, MemoryPromotion, DictionaryAddition, SpaceSettingsEdit {
   TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId);

   /**
    * The no-secret check of E1.10 on the revised file and the pull request text:
    * strict, any secret refused with {@code DeliveryBlocked}, for what a person
    * did not write in the team folder themselves (a learned value, a value
    * observed in traffic, the configuration).
    */
   default CheckResult secretCheck(RevisedFile file, PullRequestText description) {
      return file.secretCheck(description);
   }
}
