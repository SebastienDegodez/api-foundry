package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.proposal.query.TeamFolderChanges.PreparedChange;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;

/**
 * Handles {@link PreviewTeamFolderChange} (E5.3): the pull request the edit
 * would open, its file, branch, diff, title and body, and the flags of its
 * no-secret check. An edit a generation could not read is refused, so no pull
 * request is prepared; nothing is written.
 */
public final class PreviewTeamFolderChangeHandler {
   private final TeamFolderChanges changes;

   public PreviewTeamFolderChangeHandler(ReviseTeamFolder revise, PullRequestLanguages languages,
         TeamFolderWording wording) {
      this.changes = new TeamFolderChanges(revise, languages, wording);
   }

   public TeamFolderChangePreview handle(PreviewTeamFolderChange query) {
      PreparedChange change = changes.prepare(query.teamSpaceId(), query.edit(), query.author());
      return new TeamFolderChangePreview(change.file().path().value(), change.file().branch().value(),
            change.differences().added(), change.differences().removed(), change.differences().stream()
                  .map(line -> new DiffLine(LineKind.valueOf(line.change().name()), line.text())).toList(),
            change.description().title().value(), change.description().body().value(), change.flags());
   }
}
