package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;

/** Technique codes the entry point receives, and the algorithm each runs. */
class TechniqueTest {
   @Test
   void findsATechniqueByItsCode() {
      assertEquals(Technique.EQUIVALENCE_PARTITIONS, Technique.withText("equivalence-partitions"));
   }

   @Test
   void refusesAnUnknownCodeNamingIt() {
      assertEquals("random", assertThrows(TechniqueNotSupported.class, () -> Technique.withText("random")).technique());
   }

   @Test
   void noCodeSelectsTheGherkinTechnique() {
      assertEquals("gherkin",
            assertThrows(TechniqueNotSupported.class, () -> Technique.withText("gherkin")).technique());
      assertEquals("gherkin", Technique.GHERKIN.text());
   }

   @Test
   void noCodeSelectsTheTrafficTechnique() {
      assertEquals("traffic",
            assertThrows(TechniqueNotSupported.class, () -> Technique.withText("traffic")).technique());
      assertEquals("traffic", Technique.TRAFFIC.text());
   }

}
