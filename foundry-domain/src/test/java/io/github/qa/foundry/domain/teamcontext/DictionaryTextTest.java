package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import java.util.stream.Stream;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.MethodSource;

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
   // An edit typed in the web page comes back with \n endings: it is written
   // with the endings of the file it revises, its final line ending included
   @ParameterizedTest
   @MethodSource("writings")
   void isWrittenWithTheLineEndingsOfTheCurrentFile(String edited, String current, String written) {
      assertEquals(written, new DictionaryText(edited).writtenLike(current).value());
   }

   static Stream<Arguments> writings() {
      return Stream.of(
            Arguments.of("name\nEclair\nParis-Brest\n", "name\r\nEclair\r\n", "name\r\nEclair\r\nParis-Brest\r\n"),
            Arguments.of("name\nEclair\nParis-Brest", "name\r\nEclair\r\n", "name\r\nEclair\r\nParis-Brest\r\n"),
            Arguments.of("name\nEclair\nParis-Brest\n", "name\nEclair", "name\nEclair\nParis-Brest"),
            Arguments.of("name\r\nEclair", "name\nEclair\n", "name\nEclair\n"),
            Arguments.of("name\nEclair", "", "name\nEclair\n"), Arguments.of("", "name\n", ""));
   }
}
