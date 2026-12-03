package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;
import org.junit.jupiter.api.Test;

/**
 * The version a change calls for keeps the contract's numbering (E1.14):
 * {@code 1.3.0} → {@code 2.0.0} for a breaking change, {@code 1.4.0} for a
 * compatible one (the examples of the story).
 */
class ContractVersionTest {
   @ParameterizedTest
   @CsvSource({"1.3.0, MAJOR, 2.0.0", "1.3.0, MINOR, 1.4.0", "1.3.0, PATCH, 1.3.1", "1.3, MAJOR, 2.0",
         "1.3, MINOR, 1.4", "1.3, PATCH, 1.3.1", "1, MAJOR, 2", "1, MINOR, 1.1", "1, PATCH, 1.0.1",
         "0.9.12, MINOR, 0.10.0", "2.7.4, MAJOR, 3.0.0"})
   void theNextVersionKeepsTheNumbering(String current, VersionBump bump, String next) {
      assertEquals(Optional.of(new ContractVersion(next)), new ContractVersion(current).next(bump));
   }

   @ParameterizedTest
   @ValueSource(strings = {"v1", "1.3.0-beta", "1.2.3.4", "", "1..3", "latest"})
   void aVersionThatIsNotNumberedHasNoNextVersion(String current) {
      assertEquals(Optional.empty(), new ContractVersion(current).next(VersionBump.MAJOR));
   }

   @Test
   void aVersionIsNeverAbsent() {
      assertThrows(IllegalArgumentException.class, () -> new ContractVersion(null));
   }
}
