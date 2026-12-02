package io.github.qa.foundry.app.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceReason;
import io.github.qa.foundry.domain.shared.Language;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * A broken constraint reads in the person's language, where under the edited
 * value it broke included.
 */
class ConformanceViewTest {
   @ParameterizedTest(name = "{0} {1} at [{2}] reads {3} and {4}")
   @CsvSource(delimiter = '|', value = {
         "OUT_OF_ENUM    | 'S, M, L' | ''    | hors de l'enum S, M, L | outside the enum S, M, L",
         "REQUIRED_FIELD |           | email | champ obligatoire (en email) | required field (at email)",
         "WRONG_TYPE     | string    | email | type attendu string (en email) | expected type string (at email)"})
   void readsInTheChosenLanguageWithWhereItBroke(ConformanceReason reason, String allowed, String location,
         String french, String english) {
      ConformanceFinding finding = new ConformanceFinding(reason, allowed, location);

      assertEquals(french, ConformanceView.message(finding, Language.FRENCH));
      assertEquals(english, ConformanceView.message(finding, Language.ENGLISH));
   }
}
