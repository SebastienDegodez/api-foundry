package io.github.qa.foundry.application.teamcontext;

import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;

/**
 * Test bindings: an administrator who bound each team space to exactly the
 * repositories its settings name, so that a test about something else reaches
 * what the team declares.
 */
public final class AdminBindings {
   private AdminBindings() {
   }

   /** Each team space bound to the repositories its settings name. */
   public static TeamBindings sameAs(TeamRepositories settings) {
      return teamSpace -> new BoundRepositories(settings.repositories(teamSpace).names().stream()
            .map(repository -> new RepositoryScope(repository.forge(), repository.value())).toList());
   }

   /**
    * Repository access for a team whose settings name these repositories, each
    * also bound by the administrator.
    */
   public static RepositoryAccess declaredAndBound(TeamRepositories settings) {
      return new RepositoryAccess(settings, sameAs(settings));
   }
}
