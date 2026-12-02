package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullSource;
import org.junit.jupiter.params.provider.ValueSource;

/** A seed is written in the configuration; a blank one is no seed (E1.7). */
class SeedTest {

   @Test
   void keepsTheSeedAsWritten() {
      assertEquals("4211", new Seed("4211").value());
   }

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "  "})
   void aBlankSeedIsRefused(String text) {
      assertThrows(IllegalArgumentException.class, () -> new Seed(text));
   }
}
