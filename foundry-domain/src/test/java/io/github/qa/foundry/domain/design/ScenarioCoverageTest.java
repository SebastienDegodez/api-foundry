package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * What one attached feature file gives at step 2 of Generate (E1.3, PRD §19
 * Générer zone 5): its scenarios, the linked then the uncovered, and the
 * operations they link to, each once.
 */
class ScenarioCoverageTest {
   private static final String FEATURE = "features/claims.feature";
   private static final OperationKey READ = new OperationKey("GET /claims/{claimId}");
   private static final OperationKey CLOSE = new OperationKey("POST /claims/{claimId}/close");

   @Test
   void theScenariosAreTheLinkedThenTheUncoveredAndSameNamedOnesCountTwice() {
      ScenarioCoverage coverage = new ScenarioLinker().link(
            List.of(tagged("Consulter", READ), tagged("Consulter", READ), tagged("Clore", CLOSE),
                  Scenario.of(FEATURE, "Suivre", List.of(), List.of("Lina suit"), ScenarioRows.none())),
            new ScenarioMappings(List.of(), List.of()), List.of(READ, CLOSE));

      assertEquals(List.of(FEATURE + "#consulter", FEATURE + "#consulter", FEATURE + "#clore", FEATURE + "#suivre"),
            coverage.scenarios().stream().map(ScenarioReference::text).toList());
      assertEquals(List.of(READ, CLOSE), coverage.linkedOperations());
   }

   private static Scenario tagged(String name, OperationKey operation) {
      return Scenario.of(FEATURE, name, List.of("@operation:" + operation.value().replace(' ', '_')), List.of(),
            ScenarioRows.none());
   }
}
