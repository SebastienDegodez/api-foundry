package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Whether a team space may read a repository's files (E5.6, §11 Isolation): one
 * its settings allow, or any while it is at its first launch, about to name the
 * repository of its contracts. Published by Team context for Test design.
 */
public final class RepositoryDeclaration {
   private final TeamRepositories repositories;
   private final TeamSetups setups;

   public RepositoryDeclaration(TeamRepositories repositories, TeamSetups setups) {
      this.repositories = repositories;
      this.setups = setups;
   }

   public boolean mayRead(TeamSpaceId teamSpaceId, RepositoryName repository) {
      return repositories.repositories(teamSpaceId).allows(repository) || setups.state(teamSpaceId).firstLaunch();
   }
}
