package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;

/** An algorithm reference as PRD §8 writes it. */
class AlgorithmRefTest {
   @Test
   void isWrittenWithItsVersion() {
      assertEquals("boundary.values v1", new AlgorithmRef("boundary.values", 1).text());
   }

   @Test
   void needsAnIdentifier() {
      assertThrows(IllegalArgumentException.class, () -> new AlgorithmRef(" ", 1));
   }

   @Test
   void startsAtVersion1() {
      assertThrows(IllegalArgumentException.class, () -> new AlgorithmRef("boundary.values", 0));
      assertEquals(1, new AlgorithmRef("boundary.values", 1).version());
   }
}
