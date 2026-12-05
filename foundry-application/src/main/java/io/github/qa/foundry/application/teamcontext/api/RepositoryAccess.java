package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Whether a team space may reach a repository (E1.1, E1.5, E5.6, §11
 * Isolation): the question Test design asks before reading a contract and
 * Proposal and decision before opening a pull request, before any forge is
 * asked. Both the team's settings must name the repository and an administrator
 * must have bound it to the team space: a team naming someone else's repository
 * in its own settings reaches nothing. Published by Team context; deny by
 * default.
 */
public final class RepositoryAccess {
   private final TeamRepositories teamRepositories;
   private final TeamBindings bindings;

   public RepositoryAccess(TeamRepositories teamRepositories, TeamBindings bindings) {
      this.teamRepositories = teamRepositories;
      this.bindings = bindings;
   }

   public boolean allows(TeamSpaceId teamSpaceId, RepositoryName repository) {
      return teamRepositories.repositories(teamSpaceId).allows(repository)
            && bindings.repositoriesOf(teamSpaceId).covers(repository);
   }
}
