package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The confidence threshold: a decimal from 0 to 1 with at most two decimals,
 * written with two (E4.3, E5.3).
 */
class ConfidenceThresholdTest {

   @ParameterizedTest
   @ValueSource(strings = {"1.5", "1.01", "-0.1", "0.905", "0.001", "abc", "", "0,90"})
   void anythingElseIsRefusedNamingTheText(String typed) {
      ConfidenceThresholdInvalid refused = assertThrows(ConfidenceThresholdInvalid.class,
            () -> ConfidenceThreshold.written(typed));

      assertEquals(typed, refused.text());
   }

}
