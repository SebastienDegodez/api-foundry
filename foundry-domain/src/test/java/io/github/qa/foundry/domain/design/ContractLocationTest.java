package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullSource;
import org.junit.jupiter.params.provider.ValueSource;

/** Where a contract file lives in a git repository (E1.1). */
class ContractLocationTest {

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "/openapi.yaml", "../secrets.yaml", "contracts/../../x.yaml", "contracts/",
         "openapi.yaml?ref=x"})
   void refusesAPathLeavingTheRepository(String text) {
      assertThrows(RepositoryLocationInvalid.class, () -> new ContractPath(text));
   }
}
