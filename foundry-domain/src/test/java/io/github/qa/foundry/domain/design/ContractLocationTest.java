package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullSource;
import org.junit.jupiter.params.provider.ValueSource;

/** Where a contract file lives in a git repository (E1.1). */
class ContractLocationTest {

   @Test
   void locatesAContractFileOnABranch() {
      ContractLocation location = ContractLocation.of(Forge.GITHUB, "payments/order-api", "main",
            "contracts/order-api.yaml");

      assertEquals(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"), location.branch());
      assertEquals(new ContractPath("contracts/order-api.yaml"), location.path());
   }

   @ParameterizedTest
   @ValueSource(strings = {"openapi.yaml", "contracts/order-api.yaml"})
   void namesAPathFromTheRepositoryRoot(String text) {
      assertEquals(text, new ContractPath(text).value());
   }

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "/openapi.yaml", "../secrets.yaml", "contracts/../../x.yaml", "contracts/",
         "openapi.yaml?ref=x"})
   void refusesAPathLeavingTheRepository(String text) {
      assertThrows(RepositoryLocationInvalid.class, () -> new ContractPath(text));
   }
}
