package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertFalse;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import org.junit.jupiter.api.Test;

/**
 * The repositories a team space may reach (E1.1, E1.5, §11 Isolation): only
 * those its settings name, none by default.
 */
class AllowedRepositoriesTest {
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");

   @Test
   void allowsNoneByDefault() {
      assertFalse(AllowedRepositories.none().allows(ORDER_API));
   }
}
