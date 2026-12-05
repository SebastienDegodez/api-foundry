package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.math.BigDecimal;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

class ObservedNumberTest {
   static Stream<Arguments> numbers() {
      String longest = "1" + "0".repeat(ObservedNumber.LONGEST_NUMBER - 1);
      return Stream.of(Arguments.of("4.5", Optional.of(new BigDecimal("4.5"))),
            Arguments.of(longest, Optional.of(new BigDecimal(longest))), Arguments.of(longest + "0", Optional.empty()),
            Arguments.of("1e1000", Optional.of(new BigDecimal("1e1000"))),
            Arguments.of("1e-1000", Optional.of(new BigDecimal("1e-1000"))), Arguments.of("1e1001", Optional.empty()),
            Arguments.of("1e-1001", Optional.empty()), Arguments.of("1e9999999999", Optional.empty()),
            Arguments.of("1e2147483648", Optional.empty()), Arguments.of("1e-9999999999", Optional.empty()),
            Arguments.of("\"4.5\"", Optional.empty()));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("numbers")
   void aNumberIsReadOnlyWhenItIsSafeToCompare(String json, Optional<BigDecimal> expected) {
      assertEquals(expected, ObservedNumber.of(new ExampleValue(json)));
   }
}
