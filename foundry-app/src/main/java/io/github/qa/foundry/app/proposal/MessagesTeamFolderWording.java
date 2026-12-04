package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.domain.shared.Language;

/**
 * The words of the pull request of a team folder change, read from the message
 * file of the team space's language (E5.3, E1.21).
 */
public final class MessagesTeamFolderWording implements TeamFolderWording {
   @Override
   public String title(Language language, String path) {
      return Messages.text(language, "pr.teamFolder.title", path);
   }

   @Override
   public String body(Language language, String author, int addedLines, int removedLines) {
      return Messages.text(language, "pr.teamFolder.body", author, addedLines, removedLines);
   }

   @Override
   public String flagged(Language language, String path, String kind) {
      return Messages.text(language, "pr.teamFolder.flagged", path, kind);
   }
}
