package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import java.util.List;

/** Handles {@link PreviewTeamFolderChange} (E5.3): nothing is written. */
public final class PreviewTeamFolderChangeHandler {
   private final ReviseTeamFolder revise;
   private final PullRequestLanguages languages;
   private final TeamFolderWording wording;

   public PreviewTeamFolderChangeHandler(ReviseTeamFolder revise, PullRequestLanguages languages,
         TeamFolderWording wording) {
      this.revise = revise;
      this.languages = languages;
      this.wording = wording;
   }

   public TeamFolderChangePreview handle(PreviewTeamFolderChange query) {
      return new TeamFolderChangePreview("", "", 0, 0, List.of(), "", "");
   }
}
