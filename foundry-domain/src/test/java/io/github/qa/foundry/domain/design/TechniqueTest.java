package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Optional;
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

   @Test
   void runsVersion1OfItsAlgorithmOrNone() {
      assertEquals(Optional.of(new AlgorithmRef("boundary.values", 1)), Technique.BOUNDARY_VALUES.algorithm());
      assertEquals(Optional.empty(), Technique.NOMINAL.algorithm());
   }
}
