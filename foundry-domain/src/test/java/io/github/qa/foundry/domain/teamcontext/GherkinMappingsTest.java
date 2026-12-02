package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.List;
import org.junit.jupiter.api.Test;

/** The section gherkin of .foundry/mappings.yaml (story #18, PRD §14). */
class GherkinMappingsTest {
   private static final OperationKey ORDER = new OperationKey("POST /orders");

   @Test
   void aMappingHasASourceAndAnOperation() {
      assertThrows(IllegalArgumentException.class, () -> new GherkinMapping(" ", ORDER));
      assertThrows(IllegalArgumentException.class, () -> new GherkinMapping(null, ORDER));
      assertThrows(IllegalArgumentException.class, () -> new GherkinMapping("features/a.feature#b", null));
   }

   @Test
   void theMappingsKeepTheirFileOrderAndCannotChange() {
      List<GherkinMapping> scenarios = new ArrayList<>(List.of(new GherkinMapping("features/a.feature#b", ORDER)));
      GherkinMappings mappings = new GherkinMappings(scenarios, List.of());
      scenarios.clear();

      assertEquals(List.of(new GherkinMapping("features/a.feature#b", ORDER)), mappings.scenarios());
      assertThrows(UnsupportedOperationException.class, () -> mappings.steps().add(null));
      assertEquals(new GherkinMappings(List.of(), List.of()), GherkinMappings.none());
   }
}
