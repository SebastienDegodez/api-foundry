package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullSource;
import org.junit.jupiter.params.provider.ValueSource;
import org.junit.jupiter.api.Test;

/**
 * The names of a repository and of a branch (E1.1, E1.5): segments of git names
 * every forge reads alike, anything else refused before a forge is asked.
 */
class RepositoryBranchTest {

   @ParameterizedTest
   @ValueSource(strings = {"payments/order-api", "my_org/api.v2"})
   void namesAGitHubRepositoryByItsOwnerAndName(String text) {
      RepositoryName repository = new RepositoryName(Forge.GITHUB, text);

      assertEquals(text, repository.value());
      assertEquals(Forge.GITHUB, repository.forge());
   }

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "order-api", "payments/", "/order-api", "payments//order-api", "payments/../order-api",
         "payments/.hidden", "payments/order-api.", "payments/order..api", "payments/order-api.lock",
         "acme/payments/order-api", "acme/payments/order-api", "payments/order api", "payments\\order-api",
         "https://github.com/payments/order-api"})
   void refusesWhatNamesNoRepositoryNamingTheText(String text) {
      RepositoryLocationInvalid refusal = assertThrows(RepositoryLocationInvalid.class,
            () -> new RepositoryName(Forge.GITHUB, text));

      assertEquals(String.valueOf(text), refusal.text());
      assertEquals("RepositoryLocationInvalid", refusal.getMessage());
   }

   @ParameterizedTest
   @ValueSource(strings = {"contoso/Payments/order-api", "my_org/Order.Team/api-v2"})
   void namesAnAzureDevOpsRepositoryByItsOrganizationProjectAndName(String text) {
      RepositoryName repository = new RepositoryName(Forge.AZURE_DEVOPS, text);

      assertEquals(text, repository.value());
      assertEquals(Forge.AZURE_DEVOPS, repository.forge());
   }

   @ParameterizedTest
   @ValueSource(strings = {"Payments/order-api", "contoso/Payments/order-api/extra", "contoso//order-api",
         "contoso/Pay ments/order-api", "contoso/../order-api"})
   void refusesAnAzureDevOpsNameThatIsNotThreeSegments(String text) {
      assertEquals(text,
            assertThrows(RepositoryLocationInvalid.class, () -> new RepositoryName(Forge.AZURE_DEVOPS, text)).text());
   }

   @ParameterizedTest
   @ValueSource(strings = {"main", "release/1.3", "foundry/order-api-1.3", "a"})
   void namesABranchByItsGitName(String text) {
      assertEquals(text, new BranchName(text).value());
   }

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "release/", "..", ".", "main.lock", "feature~1", "main:x", "a b"})
   void refusesWhatNamesNoBranch(String text) {
      assertThrows(RepositoryLocationInvalid.class, () -> new BranchName(text));
   }

   @Test
   void namesAForgeAsATeamNamesIt() {
      assertEquals(Forge.GITHUB, Forge.named("github"));
      assertEquals("github", Forge.GITHUB.identifier());
      assertEquals("GitHub", Forge.GITHUB.displayName());
      assertEquals(Forge.AZURE_DEVOPS, Forge.named("azure-devops"));
      assertEquals("azure-devops", Forge.AZURE_DEVOPS.identifier());
      assertEquals("Azure DevOps", Forge.AZURE_DEVOPS.displayName());
      assertEquals("gitlab", assertThrows(RepositoryLocationInvalid.class, () -> Forge.named("gitlab")).text());
      assertEquals("null", assertThrows(RepositoryLocationInvalid.class, () -> Forge.named(null)).text());
   }

   @Test
   void namesABranchOfARepository() {
      RepositoryBranch branch = RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "release/1.3");

      assertEquals(new RepositoryName(Forge.GITHUB, "payments/order-api"), branch.repository());
      assertEquals(new BranchName("release/1.3"), branch.branch());
   }
}
