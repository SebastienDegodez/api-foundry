package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Whether a team space may reach a repository (E1.1, E1.5, §11 Isolation): the
 * question Test design asks before reading a contract and Proposal and decision
 * before opening a pull request, before any forge is asked. Published by Team
 * context; deny by default.
 */
public final class RepositoryAccess {
   private final TeamRepositories teamRepositories;

   public RepositoryAccess(TeamRepositories teamRepositories) {
      this.teamRepositories = teamRepositories;
   }

   public boolean allows(TeamSpaceId teamSpaceId, RepositoryName repository) {
      return teamRepositories.repositories(teamSpaceId).allows(repository);
   }
}
