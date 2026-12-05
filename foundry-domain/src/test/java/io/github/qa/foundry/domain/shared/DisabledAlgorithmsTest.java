package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.Arrays;
import java.util.List;
import org.junit.jupiter.api.Test;

/** What a team switched off, by identifier (E1.12). */
class DisabledAlgorithmsTest {
   private static final AlgorithmRef BOUNDARY = new AlgorithmRef("boundary.values", 1);

   @Test
   void switchesOffEveryVersionOfTheAlgorithmItNames() {
      DisabledAlgorithms disabled = DisabledAlgorithms.of(List.of("boundary.values"));

      assertTrue(disabled.disables(BOUNDARY));
      assertTrue(disabled.disables(new AlgorithmRef("boundary.values", 2)));
      assertFalse(disabled.disables(new AlgorithmRef("state.transitions", 1)));
   }

   @Test
   void keepsTheOrderItWasWrittenInAndEachNameOnce() {
      assertEquals(List.of(new AlgorithmName("b"), new AlgorithmName("a")),
            DisabledAlgorithms.of(List.of(" b ", "a", "b", "", "  ")).names());
   }

   @Test
   void ignoresAnAbsentName() {
      assertEquals(List.of(new AlgorithmName("a")), DisabledAlgorithms.of(Arrays.asList(null, "a")).names());
   }

   @Test
   void switchesNothingOffByDefault() {
      assertTrue(DisabledAlgorithms.none().names().isEmpty());
      assertFalse(DisabledAlgorithms.none().disables(BOUNDARY));
   }

   @Test
   void anAlgorithmNameIsNotBlank() {
      assertThrows(IllegalArgumentException.class, () -> new AlgorithmName(" "));
      assertThrows(IllegalArgumentException.class, () -> new AlgorithmName(null));
   }
}
