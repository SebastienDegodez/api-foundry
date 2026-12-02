package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.NullAndEmptySource;
import org.junit.jupiter.params.provider.ValueSource;

class ContractFilePatternTest {
   private static final ContractFilePattern OPENAPI = new ContractFilePattern("**/openapi.{yaml,json}");

   @ParameterizedTest
   @ValueSource(strings = {"openapi.yaml", "orders/openapi.yaml", "apis/refunds/openapi.json"})
   void aLeadingDoubleStarMatchesTheRootFolderAndEverySubFolder(String path) {
      assertTrue(OPENAPI.matches(path));
   }

   @ParameterizedTest
   @ValueSource(strings = {"README.md", "refunds/openapi-notes.md", "openapi.yml"})
   void otherFilesAreNotContracts(String path) {
      assertFalse(OPENAPI.matches(path));
   }

   @ParameterizedTest
   @CsvSource({"openapi.yaml, openapi.yaml, true", "openapi.yaml, orders/openapi.yaml, false",
         "specs/*.yaml, specs/order.yaml, true"})
   void aPatternWithoutDoubleStarMatchesItsOwnFolder(String pattern, String path, boolean matches) {
      assertEquals(matches, new ContractFilePattern(pattern).matches(path));
   }

   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = {"  ", "**/openapi.{yaml,json"})
   void aBlankPatternOrOneThatIsNotAGlobIsRefused(String pattern) {
      ContractFilePatternInvalid refusal = assertThrows(ContractFilePatternInvalid.class,
            () -> new ContractFilePattern(pattern));
      assertEquals(String.valueOf(pattern), refusal.text());
   }
}
