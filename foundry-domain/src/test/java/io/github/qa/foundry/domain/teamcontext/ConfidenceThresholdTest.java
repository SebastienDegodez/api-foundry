package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The confidence threshold: a decimal from 0 to 1 with at most two decimals,
 * written with two (E4.3, E5.3).
 */
class ConfidenceThresholdTest {

   @ParameterizedTest
   @CsvSource({"0.9, 0.90", "0.90, 0.90", "0.900, 0.90", "0, 0.00", "1, 1.00", "1.00, 1.00", "' 0.85 ', 0.85",
         "0.01, 0.01"})
   void isWrittenWithTwoDecimals(String typed, String written) {
      assertEquals(written, ConfidenceThreshold.written(typed).text());
   }

   @ParameterizedTest
   @ValueSource(strings = {"1.5", "1.01", "-0.1", "0.905", "0.001", "abc", "", "0,90"})
   void anythingElseIsRefusedNamingTheText(String typed) {
      ConfidenceThresholdInvalid refused = assertThrows(ConfidenceThresholdInvalid.class,
            () -> ConfidenceThreshold.written(typed));

      assertEquals(typed, refused.text());
   }

   @Test
   void aConfigurationWithoutThresholdHasTheDefaultOne() {
      assertEquals("0.80", ConfidenceThreshold.unset().text());
   }
}
