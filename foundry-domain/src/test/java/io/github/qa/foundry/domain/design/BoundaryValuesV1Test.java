package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.Schemas.bounded;
import static io.github.qa.foundry.domain.design.Schemas.exclusive;
import static io.github.qa.foundry.domain.design.Schemas.inclusive;
import static io.github.qa.foundry.domain.design.Schemas.lengths;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;
import org.junit.jupiter.api.Test;

/**
 * boundary.values v1 over the bounds no scenario of story #12 declares
 * (combinatorial economy): integer and exclusive bounds, one bound alone, equal
 * bounds, lengths. Each value is written {@code case=json:validity}.
 */
class BoundaryValuesV1Test {
   private final BoundaryValuesV1 algorithm = new BoundaryValuesV1();

   static Stream<Arguments> bounds() {
      return Stream.of(
            Arguments.of("price 0.01 to 999.99 (PRD §8)", bounded("number", inclusive("0.01"), inclusive("999.99")),
                  List.of("0.01=0.01:valid", "0.00=0.00:invalid", "999.99=999.99:valid", "1000.00=1000.00:invalid")),
            Arguments.of("integer 1 to 10", bounded("integer", inclusive("1"), inclusive("10")),
                  List.of("1=1:valid", "0=0:invalid", "10=10:valid", "11=11:invalid")),
            Arguments.of("exclusive 0 and 100", bounded("integer", exclusive("0"), exclusive("100")),
                  List.of("1=1:valid", "0=0:invalid", "99=99:valid", "100=100:invalid")),
            Arguments.of("exclusive decimals", bounded("number", exclusive("1.5"), exclusive("2.5")),
                  List.of("1.6=1.6:valid", "1.5=1.5:invalid", "2.4=2.4:valid", "2.5=2.5:invalid")),
            Arguments.of("exclusive 0 and 1, one step apart: only the bounds, invalid",
                  bounded("number", exclusive("0"), exclusive("1")), List.of("0=0:invalid", "1=1:invalid")),
            Arguments.of("exclusive minimum 0 coarser than the maximum 0.5",
                  bounded("number", exclusive("0"), inclusive("0.5")),
                  List.of("0=0:invalid", "0.5=0.5:valid", "0.6=0.6:invalid")),
            Arguments.of("minimum alone, negative", bounded("integer", inclusive("-5"), null),
                  List.of("-5=-5:valid", "-6=-6:invalid")),
            Arguments.of("maximum alone, written with an exponent", bounded("number", null, inclusive("1E+2")),
                  List.of("100=100:valid", "101=101:invalid")),
            Arguments.of("equal bounds appear once", bounded("integer", inclusive("5"), inclusive("5")),
                  List.of("5=5:valid", "4=4:invalid", "6=6:invalid")),
            Arguments.of("name 2 to 30 characters (PRD §8)", lengths(2, 30),
                  List.of("length 2=\"aa\":valid", "length 1=\"a\":invalid",
                        "length 30=\"" + "a".repeat(30) + "\":valid", "length 31=\"" + "a".repeat(31) + "\":invalid")),
            Arguments.of("no length below nothing", lengths(0, null), List.of("length 0=\"\":valid")),
            Arguments.of("maxLength alone", lengths(null, 1),
                  List.of("length 1=\"a\":valid", "length 2=\"aa\":invalid")),
            Arguments.of("no bound, no value", Schemas.scalar("integer"), List.of()));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("bounds")
   void designsEachBoundAndTheValueJustOutside(String bound, SchemaSpec field, List<String> expected) {
      assertEquals(expected,
            algorithm.values(field).stream().map(
                  value -> value.caseName() + "=" + value.value().json() + ":" + (value.valid() ? "valid" : "invalid"))
                  .toList());
   }

   @Test
   void isBoundaryValuesVersion1() {
      assertEquals(new AlgorithmRef("boundary.values", 1), algorithm.reference());
   }
}
