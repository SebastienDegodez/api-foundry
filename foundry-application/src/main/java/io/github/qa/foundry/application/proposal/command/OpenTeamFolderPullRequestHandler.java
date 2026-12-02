package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.TeamFolderChanges;
import io.github.qa.foundry.application.proposal.query.TeamFolderChanges.PreparedChange;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;

/**
 * Handles {@link OpenTeamFolderPullRequest} (E5.3, principle 1). A base
 * repository the team space's settings do not allow is refused first, as one
 * the forge does not reach ({@code ForgeRepositoryNotFound}, §11 Isolation).
 * Then the edit is revised again, so an edit a generation could not read never
 * reaches the forge, and the forge opens the pull request of the one revised
 * file on its own branch. Foundry remembers nothing: the pull request is the
 * record of the change.
 */
public final class OpenTeamFolderPullRequestHandler {
   private final RepositoryAccess access;
   private final TeamFolderChanges changes;
   private final PullRequestForge forge;

   public OpenTeamFolderPullRequestHandler(RepositoryAccess access, ReviseTeamFolder revise,
         PullRequestLanguages languages, TeamFolderWording wording, PullRequestForge forge) {
      this.access = access;
      this.changes = new TeamFolderChanges(revise, languages, wording);
      this.forge = forge;
   }

   public OpenedPullRequest handle(OpenTeamFolderPullRequest command) {
      if (!access.allows(command.teamSpaceId(), command.base().repository())) {
         throw new ForgeRepositoryNotFound(command.base());
      }
      PreparedChange change = changes.prepare(command.teamSpaceId(), command.edit(), command.author());
      return forge.open(PullRequestDelivery.of(command.base(), change.file(), change.description()));
   }
}
