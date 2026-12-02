package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Whether a team space may read a repository's files at its first launch (E5.6,
 * §11 Isolation): only one an administrator bound to it. Deny by default; the
 * state of the first launch unlocks nothing. Published by Team context for Test
 * design.
 */
public final class RepositoryDeclaration {
   private final TeamBindings bindings;

   public RepositoryDeclaration(TeamBindings bindings) {
      this.bindings = bindings;
   }

   public boolean mayRead(TeamSpaceId teamSpaceId, RepositoryName repository) {
      return bindings.repositoriesOf(teamSpaceId).covers(repository);
   }
}
