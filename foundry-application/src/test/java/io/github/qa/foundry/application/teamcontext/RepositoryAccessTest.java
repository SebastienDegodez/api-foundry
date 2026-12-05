package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * A team space reaches a repository only when its settings name it and an
 * administrator bound it to the team space (E1.5, E5.6, §11 Isolation).
 */
class RepositoryAccessTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final RepositoryName CLAIMS_API = new RepositoryName(Forge.GITHUB, "claims/claims-api");

   private static RepositoryAccess access(List<RepositoryName> named, List<RepositoryScope> bound) {
      return new RepositoryAccess(teamSpace -> new AllowedRepositories(named),
            teamSpace -> new BoundRepositories(bound));
   }

   @Test
   void reaches_a_repository_its_settings_name_and_the_administrator_bound() {
      RepositoryAccess access = access(List.of(ORDER_API), List.of(new RepositoryScope(Forge.GITHUB, "payments/*")));

      assertTrue(access.allows(PAYMENTS, ORDER_API));
   }

   @Test
   void refuses_another_team_repository_its_settings_name_but_no_administrator_bound() {
      RepositoryAccess access = access(List.of(ORDER_API, CLAIMS_API),
            List.of(new RepositoryScope(Forge.GITHUB, "payments/*")));

      assertFalse(access.allows(PAYMENTS, CLAIMS_API));
   }

   @Test
   void refuses_a_bound_repository_its_settings_do_not_name() {
      RepositoryAccess access = access(List.of(), List.of(new RepositoryScope(Forge.GITHUB, "payments/*")));

      assertFalse(access.allows(PAYMENTS, ORDER_API));
   }

   @Test
   void refuses_everything_when_nothing_is_bound() {
      RepositoryAccess access = new RepositoryAccess(teamSpace -> new AllowedRepositories(List.of(ORDER_API)),
            teamSpace -> BoundRepositories.none());

      assertFalse(access.allows(PAYMENTS, ORDER_API));
   }
}
