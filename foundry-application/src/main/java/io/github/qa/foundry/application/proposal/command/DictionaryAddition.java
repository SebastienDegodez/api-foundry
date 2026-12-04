package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * A value observed in traffic a person promotes into the dictionary it is
 * proposed to, by a pull request (E4.7): that dictionary and the value.
 */
public record DictionaryAddition(String dictionary, String value) implements TeamFolderEdit {
   @Override
   public TeamFolderRevision revisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) {
      return revise.dictionaryValue(teamSpaceId, dictionary, value);
   }
}
