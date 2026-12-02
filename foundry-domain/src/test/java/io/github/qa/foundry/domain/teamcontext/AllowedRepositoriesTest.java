package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.ArrayList;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The repositories a team space may reach (E1.1, E1.5, §11 Isolation): only
 * those its settings name, none by default.
 */
class AllowedRepositoriesTest {
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final RepositoryName CLAIMS_API = new RepositoryName(Forge.GITHUB, "claims/claims-api");

   @Test
   void allowsOnlyTheRepositoriesItNames() {
      List<RepositoryName> named = new ArrayList<>(List.of(ORDER_API));
      AllowedRepositories allowed = new AllowedRepositories(named);
      named.add(CLAIMS_API);

      assertTrue(allowed.allows(ORDER_API));
      assertFalse(allowed.allows(CLAIMS_API));
   }

   @Test
   void allowsNoneByDefault() {
      assertFalse(AllowedRepositories.none().allows(ORDER_API));
   }
}
