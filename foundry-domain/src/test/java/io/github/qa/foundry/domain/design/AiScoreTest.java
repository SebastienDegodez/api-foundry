package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The score of an AI call journaled with it (§11 Audit, story #57 AC-03): the
 * share of the gaps asked whose answer was accepted, two decimals, half up.
 */
class AiScoreTest {
   @ParameterizedTest(name = "{0} of {1} → {2}")
   @CsvSource({"16, 25, 0.64", "1, 1, 1.00", "0, 3, 0.00", "2, 3, 0.67", "1, 8, 0.13", "0, 0, 0.00"})
   void theShareOfTheGapsWhoseAnswerWasAccepted(int accepted, int asked, String score) {
      assertEquals(score, new AiScore(accepted, asked).text());
   }
}
