package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/** A dictionary edited in Foundry holds no blank line (E5.3). */
class DictionaryTextTest {
   private static final DictionaryName POSTAL_CODES = new DictionaryName("postal-codes-fr.csv");

   @Test
   void aTextWithoutBlankLineIsKept() {
      DictionaryText text = new DictionaryText("address.zip\n75001\n75011\n");

      assertSame(text, text.checkedFor(POSTAL_CODES));
   }

   // The end of the last line is not a line; a blank line, spaces only
   // included, is named by its number from 1
   @ParameterizedTest
   @CsvSource({"'address.zip\n75001\n\n75011\n', 3", "'address.zip\n75001\n75011\n\n', 4", "'\naddress.zip\n', 1",
         "'address.zip\n  \n75001', 2", "'address.zip\r\n\r\n75001\r\n', 2"})
   void theFirstBlankLineIsRefusedWithItsNumber(String edited, int line) {
      DictionaryLineEmpty refused = assertThrows(DictionaryLineEmpty.class,
            () -> new DictionaryText(edited).checkedFor(POSTAL_CODES));

      assertEquals(POSTAL_CODES, refused.name());
      assertEquals(line, refused.line());
   }
}
