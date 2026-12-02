package io.github.qa.foundry.infrastructure.teamspace;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * The pull request language of the single default team space, set by
 * configuration until team spaces read their {@code .foundry/config.yaml}
 * (story #32).
 */
public final class ConfiguredPullRequestLanguages implements PullRequestLanguages {
   private final Language language;

   public ConfiguredPullRequestLanguages(Language language) {
      this.language = language;
   }

   @Override
   public Language of(TeamSpaceId teamSpaceId) {
      return language;
   }
}
