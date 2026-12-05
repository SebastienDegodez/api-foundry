package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/** Two scalars an example writes: a number only as JSON writes one (E3.8). */
class ScalarTextTest {
   @ParameterizedTest(name = "{0} vs {1} → {2}")
   @CsvSource(delimiter = '|', value = {"PAID|PAID|true", "PAID|paid|false", "42.5|42.50|true", "1000|1e3|true",
         "-0.5|-5E-1|true", "7|007|false", "007|7|false", "01234|1234|false", "7|+7|false", "7|7.|false",
         "7|' 7'|false", "007|007|true"})
   void aNumberIsTheSameHoweverJsonWritesItAnyOtherTextOnlyAsWritten(String expected, String answered, boolean same) {
      assertEquals(same, ScalarText.same(expected, answered));
   }
}
