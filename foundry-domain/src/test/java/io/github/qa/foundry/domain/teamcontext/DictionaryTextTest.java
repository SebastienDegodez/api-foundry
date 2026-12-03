package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.params.ParameterizedTest;
import java.util.stream.Stream;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/** A dictionary edited in Foundry holds no blank line (E5.3). */
class DictionaryTextTest {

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
