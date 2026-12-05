package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The retention of a team space's traffic (§11 Données, H3): a whole number of
 * days from 1 to 30, 7 by default, refused naming the bound it breaks.
 */
class RetentionDaysTest {

   @ParameterizedTest
   @CsvSource({"1, 1", "14, 14", "' 30 ', 30"})
   void aWholeNumberOfDaysWithinTheBoundsIsKept(String typed, String written) {
      assertEquals(written, RetentionDays.written(typed).text());
   }

   @ParameterizedTest
   @CsvSource({"0, 0, MINIMUM", "-3, -3, MINIMUM", "31, 31, MAXIMUM", "45, 45, MAXIMUM",
         "9999999999, 9999999999, MAXIMUM", "-9999999999, -9999999999, MINIMUM", "two, two, RANGE", "1.5, 1.5, RANGE",
         "'', '', RANGE", "+5, +5, RANGE"})
   void anythingElseIsRefusedNamingTheBoundItBreaks(String typed, String text, RetentionBound bound) {
      RetentionDaysInvalid refused = assertThrows(RetentionDaysInvalid.class, () -> RetentionDays.written(typed));

      assertEquals(text, refused.text());
      assertEquals(bound, refused.bound());
   }

   @Test
   void sevenDaysByDefaultWithinOneToThirty() {
      assertEquals("7", RetentionDays.standard().text());
      assertEquals(1, RetentionDays.minimum());
      assertEquals(30, RetentionDays.maximum());
   }
}
