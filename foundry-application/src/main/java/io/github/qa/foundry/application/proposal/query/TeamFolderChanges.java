package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.command.TeamFolderEdit;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.FileRevision;
import io.github.qa.foundry.domain.proposal.LineDifferences;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Prepares the pull request of a team folder change (E5.3): Team context
 * revises the edit, refusing one a generation could not read; the revised file
 * gives its branch and its line differences, and the title and body are written
 * in the team space's pull request language. A change holding a secret, in its
 * file or its text, is refused with {@code DeliveryBlocked} (E1.10). Nothing is
 * written.
 */
public final class TeamFolderChanges {
   private final ReviseTeamFolder revise;
   private final PullRequestLanguages languages;
   private final TeamFolderWording wording;

   public TeamFolderChanges(ReviseTeamFolder revise, PullRequestLanguages languages, TeamFolderWording wording) {
      this.revise = revise;
      this.languages = languages;
      this.wording = wording;
   }

   /** The revised file of this edit, its differences and its pull request text. */
   public PreparedChange prepare(TeamSpaceId teamSpaceId, TeamFolderEdit edit, Reviewer author) {
      TeamFolderRevision revision = edit.revisedBy(revise, teamSpaceId);
      RevisedFile file = new RevisedFile(new DocumentPath(revision.path()),
            new FileRevision(revision.current(), revision.revised()));
      LineDifferences differences = file.revision().differences();
      Language language = languages.of(teamSpaceId);
      PullRequestText description = new PullRequestText(wording.title(language, revision.path()),
            wording.body(language, author.name(), differences.added(), differences.removed()));
      file.requireNoSecret(description);
      return new PreparedChange(file, differences, description);
   }

   /** A team folder change ready for its pull request. */
   public record PreparedChange(RevisedFile file, LineDifferences differences, PullRequestText description) {
   }
}
