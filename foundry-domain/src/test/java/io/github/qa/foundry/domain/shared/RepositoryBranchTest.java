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
   @ValueSource(strings = {"payments/order-api", "acme/payments/order-api", "my_org/api.v2"})
   void namesARepositoryByAtLeastTwoSegments(String text) {
      assertEquals(text, new RepositoryName(text).value());
   }

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "order-api", "payments/", "/order-api", "payments//order-api", "payments/../order-api",
         "payments/.hidden", "payments/order-api.", "payments/order..api", "payments/order-api.lock",
         "payments/order api", "payments\\order-api", "https://github.com/payments/order-api"})
   void refusesWhatNamesNoRepositoryNamingTheText(String text) {
      RepositoryLocationInvalid refusal = assertThrows(RepositoryLocationInvalid.class, () -> new RepositoryName(text));

      assertEquals(String.valueOf(text), refusal.text());
      assertEquals("RepositoryLocationInvalid", refusal.getMessage());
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
   void namesABranchOfARepository() {
      RepositoryBranch branch = RepositoryBranch.of("payments/order-api", "release/1.3");

      assertEquals(new RepositoryName("payments/order-api"), branch.repository());
      assertEquals(new BranchName("release/1.3"), branch.branch());
   }
}
