package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The eight algorithms of PRD §8 and which of them a team can switch off
 * (E1.12).
 */
class BuiltInAlgorithmsTest {
   @Test
   void listsTheEightAlgorithmsInTheOrderOfTheContextScreen() {
      assertEquals(
            List.of("equivalence.partitions v1", "boundary.values v1", "state.transitions v1", "generators.format v1",
                  "path.naming v2", "schema.inference v1", "diff.classifier v1", "traffic.dedup v1"),
            BuiltInAlgorithms.references().stream().map(AlgorithmRef::text).toList());
   }

   @Test
   void aTeamCanSwitchOffOnlyTheAlgorithmsOfTheTechniquesAPersonSelects() {
      assertEquals(List.of("boundary.values v1", "equivalence.partitions v1", "state.transitions v1"),
            Technique.switchableAlgorithms().stream().map(AlgorithmRef::text).sorted().toList());
   }
}
