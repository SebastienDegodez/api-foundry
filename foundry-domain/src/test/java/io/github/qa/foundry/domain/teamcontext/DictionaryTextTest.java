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

   // A value observed in traffic is added as the last line of its dictionary
   // (E4.7): a CSV line, quoted when it must be, or a YAML item like the last
   @ParameterizedTest
   @MethodSource("additions")
   void addsAValueAsTheLastLineOfTheDictionary(String name, String current, String value, String revised) {
      assertEquals(revised,
            new DictionaryText(current).adding(new DictionaryName(name), new MemoryValue(value)).value());
   }

   static Stream<Arguments> additions() {
      return Stream.of(Arguments.of("order-status.csv", "status\nPAID\n", "SHIPPED", "status\nPAID\nSHIPPED\n"),
            Arguments.of("order-status.csv", "status\r\nPAID", "SHIPPED", "status\r\nPAID\r\nSHIPPED\r\n"),
            Arguments.of("order-status.csv", "status\nPAID", "SHIPPED", "status\nPAID\nSHIPPED\n"),
            Arguments.of("cities.csv", "city\n", "Paris, 11e", "city\n\"Paris, 11e\"\n"),
            Arguments.of("sizes.csv", "size\n", "6\" tart", "size\n\"6\"\" tart\"\n"),
            Arguments.of("codes.csv", "code\n", " A1", "code\n\" A1\"\n"),
            Arguments.of("codes.csv", "code\n", "A1 ", "code\n\"A1 \"\n"), Arguments.of("codes.csv", "", "A1", "A1\n"),
            Arguments.of("order-status.yaml", "status:\n  - PAID\n", "SHIPPED", "status:\n  - PAID\n  - SHIPPED\n"),
            Arguments.of("order-status.yml", "status: [PAID]\n", "SHIPPED", "status: [PAID, SHIPPED]\n"));
   }
}
