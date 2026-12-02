package io.github.qa.foundry.infrastructure.teamspace;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The pull request language of each team space: the {@code prLanguage} key of
 * its {@code .foundry/config.yaml}, English when it names none (E1.21, story
 * #32). Translates Team context's {@code PrLanguage} into the shared-kernel
 * {@link Language}, so Proposal never sees a type of Team context.
 */
public final class TeamFolderPullRequestLanguages implements PullRequestLanguages {
   private final TeamFolder teamFolder;

   public TeamFolderPullRequestLanguages(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   @Override
   public Language of(TeamSpaceId teamSpaceId) {
      return Language.preferredAmong(List.of(teamFolder.configuration(teamSpaceId).pullRequestLanguage().code()));
   }
}
