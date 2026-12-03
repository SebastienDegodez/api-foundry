package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

class LanguageTest {

   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource(delimiter = '|', value = {"FRENCH | fr", "ENGLISH | en"})
   void eachLanguageHasTheTagOfItsMessageFile(Language language, String tag) {
      assertEquals(tag, language.tag());
   }
}
