package io.github.qa.foundry.application.design.query;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.design.FeatureDocument;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The bounds of the feature files a person sends (design: docs/architecture/
 * design.md, Bounded feature files): 20 files, 256 Ki characters each, the
 * limits themselves allowed.
 */
class ScenarioFileBoundsTest {

   @Test
   void twentyFilesOfTheLongestLengthAreAllowed() {
      List<FeatureDocument> features = files(20, ScenarioFileBounds.LONGEST_FILE);

      assertEquals(features, ScenarioFileBounds.bounded(features));
   }

   @Test
   void aTwentyFirstFileIsRefusedNamingTheBound() {
      TooManyScenarioFiles refusal = assertThrows(TooManyScenarioFiles.class,
            () -> ScenarioFileBounds.bounded(files(21, 10)));

      assertEquals(20, refusal.most());
   }

   @Test
   void aFileOneCharacterTooLongIsRefusedNamingIt() {
      ScenarioFileTooLong refusal = assertThrows(ScenarioFileTooLong.class,
            () -> ScenarioFileBounds.bounded(files(2, ScenarioFileBounds.LONGEST_FILE + 1)));

      assertEquals("features/1.feature", refusal.path());
      assertEquals(262144, refusal.longest());
   }

   private static List<FeatureDocument> files(int count, int length) {
      return IntStream.rangeClosed(1, count)
            .mapToObj(rank -> new FeatureDocument("features/" + rank + ".feature", "F".repeat(length))).toList();
   }
}
