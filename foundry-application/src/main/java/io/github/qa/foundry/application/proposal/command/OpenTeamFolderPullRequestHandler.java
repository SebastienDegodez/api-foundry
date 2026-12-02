package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;

/** Handles {@link OpenTeamFolderPullRequest} (E5.3, principle 1). */
public final class OpenTeamFolderPullRequestHandler {
   private final RepositoryAccess access;
   private final ReviseTeamFolder revise;
   private final PullRequestLanguages languages;
   private final TeamFolderWording wording;
   private final PullRequestForge forge;

   public OpenTeamFolderPullRequestHandler(RepositoryAccess access, ReviseTeamFolder revise,
         PullRequestLanguages languages, TeamFolderWording wording, PullRequestForge forge) {
      this.access = access;
      this.revise = revise;
      this.languages = languages;
      this.wording = wording;
      this.forge = forge;
   }

   public OpenedPullRequest handle(OpenTeamFolderPullRequest command) {
      return null;
   }
}
