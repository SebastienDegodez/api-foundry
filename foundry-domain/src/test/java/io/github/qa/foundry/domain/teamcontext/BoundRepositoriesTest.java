package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.RepositoryNotReached;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

class BoundRepositoriesTest {
   private static final BoundRepositories PAYMENTS = new BoundRepositories(
         List.of(new RepositoryScope(Forge.GITHUB, "payments/*"), new RepositoryScope(Forge.GITHUB, "shared/catalog")));

   @ParameterizedTest
   @CsvSource({"payments/order-api, true", "payments/refunds, true", "shared/catalog, true", "shared/other, false",
         "claims/claims-api, false", "payments-team/order-api, false"})
   void aRepositoryIsReachedOnlyWhenAScopeCoversIt(String repository, boolean covered) {
      assertEquals(covered, PAYMENTS.covers(new RepositoryName(Forge.GITHUB, repository)));
   }

   @Test
   void aScopeCoversOnlyItsOwnForge() {
      assertFalse(new RepositoryScope(Forge.AZURE_DEVOPS, "payments/*")
            .covers(new RepositoryName(Forge.GITHUB, "payments/order-api")));
   }

   @Test
   void noBindingReachesNothing() {
      RepositoryName orderApi = new RepositoryName(Forge.GITHUB, "payments/order-api");
      assertFalse(BoundRepositories.none().covers(orderApi));
      RepositoryNotReached refusal = assertThrows(RepositoryNotReached.class,
            () -> BoundRepositories.none().requireCovers(orderApi));
      assertEquals(orderApi, refusal.repository());
   }

   @Test
   void aCoveredRepositoryIsNotRefused() {
      assertDoesNotThrow(() -> PAYMENTS.requireCovers(new RepositoryName(Forge.GITHUB, "payments/order-api")));
   }

   @ParameterizedTest
   @ValueSource(strings = {"*", "../*", "payments/../claims", ""})
   void aScopeThatIsNotGitNamesIsRefused(String pattern) {
      assertThrows(RepositoryLocationInvalid.class, () -> new RepositoryScope(Forge.GITHUB, pattern));
   }

   // A scope names a repository by as many segments as its forge does, or a
   // prefix of fewer followed by /*: a binding that could never cover a
   // repository is refused instead of silently binding nothing
   @ParameterizedTest
   @CsvSource({"GITHUB, payments", "GITHUB, payments/order-api/extra", "GITHUB, payments/order-api/*",
         "AZURE_DEVOPS, contoso/Payments", "AZURE_DEVOPS, contoso", "AZURE_DEVOPS, contoso/Payments/order-api/*",
         "AZURE_DEVOPS, contoso/Payments/order-api/extra"})
   void aScopeOfAnotherNumberOfSegmentsThanItsForgeIsRefused(Forge forge, String pattern) {
      assertThrows(RepositoryLocationInvalid.class, () -> new RepositoryScope(forge, pattern));
   }

   @ParameterizedTest
   @CsvSource({"GITHUB, payments/*", "GITHUB, payments/order-api", "AZURE_DEVOPS, contoso/*",
         "AZURE_DEVOPS, contoso/Payments/*", "AZURE_DEVOPS, contoso/Payments/order-api"})
   void aScopeOfItsForgesSegmentsIsKept(Forge forge, String pattern) {
      assertEquals(forge.normalized(pattern), new RepositoryScope(forge, pattern).pattern());
   }

   @Test
   void aScopeNamesItsPattern() {
      assertTrue(new RepositoryScope(Forge.GITHUB, "payments/*").pattern().endsWith("/*"));
   }
}
