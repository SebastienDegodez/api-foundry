package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * A dictionary of the team folder and its whole edited text (E5.3), written by
 * a person: the team's own test data, where a credential is only flagged
 * (E1.10, PO decision: the team handles it, Foundry signals it).
 */
public record DictionaryEdit(String dictionary, String text) implements TeamFolderEdit {
   @Override
   public TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) {
      return revise.dictionary(teamSpaceId, dictionary, text);
   }

   @Override
   public CheckResult secretCheck(RevisedFile file, PullRequestText description) {
      return file.secretCheckOfTestData(description);
   }
}
