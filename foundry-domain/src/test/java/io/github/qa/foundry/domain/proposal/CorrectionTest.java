package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullAndEmptySource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * A correction replaces the one value it names, whose origin becomes the
 * reviewer, and leaves every other value of the item as it is (E5.1).
 */
class CorrectionTest {
   private final Correction correction = new Correction("request.body.price", "0.10");

   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = " ")
   void namesThePathOfTheValueItReplaces(String path) {
      assertThrows(IllegalArgumentException.class, () -> new Correction(path, "0.10"));
   }

   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = "   ")
   void writesAValueRemovingOneIsNoCorrection(String value) {
      assertThrows(IllegalArgumentException.class, () -> new Correction("request.body.price", value));
   }
}
