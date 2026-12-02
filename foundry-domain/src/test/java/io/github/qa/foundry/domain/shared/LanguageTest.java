package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

class LanguageTest {

   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource(delimiter = '|', value = {"fr | FRENCH", "en | ENGLISH", "fr-CA | FRENCH", "EN-gb | ENGLISH",
         "de,fr | FRENCH", "de,en,fr | ENGLISH", "de | ENGLISH", "'' | ENGLISH", "* | ENGLISH", "fra | ENGLISH",
         "frx-y | ENGLISH"})
   void thePreferredLanguageIsTheFirstSupportedOneElseEnglish(String tags, Language expected) {
      assertEquals(expected, Language.preferredAmong(tags.isEmpty() ? List.of() : List.of(tags.split(","))));
   }

   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource(delimiter = '|', value = {"FRENCH | fr", "ENGLISH | en"})
   void eachLanguageHasTheTagOfItsMessageFile(Language language, String tag) {
      assertEquals(tag, language.tag());
   }
}
