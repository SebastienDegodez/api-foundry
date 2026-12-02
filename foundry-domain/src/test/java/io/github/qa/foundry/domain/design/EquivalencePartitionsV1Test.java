package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.Schemas.enumerated;
import static io.github.qa.foundry.domain.design.Schemas.patterned;
import static io.github.qa.foundry.domain.design.Schemas.withExample;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * equivalence.partitions v1 over the partitions no scenario of story #12
 * declares (combinatorial economy): number and boolean enumerations, an outside
 * value already enumerated, formats and patterns. Each value is written
 * {@code case=json:validity}.
 */
class EquivalencePartitionsV1Test {
   private final EquivalencePartitionsV1 algorithm = new EquivalencePartitionsV1();

   static Stream<Arguments> partitions() {
      return Stream.of(
            Arguments.of("size S, M, L (PRD §8)", enumerated("string", "\"S\"", "\"M\"", "\"L\""),
                  List.of("M=\"M\":valid", "XL=\"XL\":invalid")),
            Arguments.of("outside value already enumerated", enumerated("string", "\"XL\"", "\"L\""),
                  List.of("L=\"L\":valid", "XXL=\"XXL\":invalid")),
            Arguments.of("numbers: the largest plus one", enumerated("integer", "1", "5", "3"),
                  List.of("5=5:valid", "6=6:invalid")),
            Arguments.of("decimals", enumerated("number", "0.5", "-1.25"),
                  List.of("-1.25=-1.25:valid", "1.5=1.5:invalid")),
            Arguments.of("booleans: no outside value", enumerated("boolean", "true", "false"),
                  List.of("false=false:valid")),
            Arguments.of("mixed values: no outside value", enumerated("string", "\"a\"", "1"), List.of("1=1:valid")),
            Arguments.of("email with its example", withExample("string", "email", "\"lea.durand@example.com\""),
                  List.of("lea.durand@example.com=\"lea.durand@example.com\":valid",
                        "not-an-email=\"not-an-email\":invalid")),
            Arguments.of("uuid without example", withExample("string", "uuid", null),
                  List.of("not-a-uuid=\"not-a-uuid\":invalid")),
            Arguments.of("date", withExample("string", "date", null), List.of("2026-02-30=\"2026-02-30\":invalid")),
            Arguments.of("date-time", withExample("string", "date-time", null),
                  List.of("2026-02-30T25:00:00Z=\"2026-02-30T25:00:00Z\":invalid")),
            Arguments.of("unsupported format", withExample("string", "iban", "\"FR76\""), List.of()),
            Arguments.of("pattern with a matching example", patterned("^[A-Z]{2}$", "\"FR\""),
                  List.of("FR=\"FR\":valid", "-=\"-\":invalid")),
            Arguments.of("first candidate matching", patterned("^-$", null), List.of("0=\"0\":invalid")),
            Arguments.of("example not matching", patterned("^[0-9]+$", "\"abc\""), List.of("-=\"-\":invalid")),
            Arguments.of("number example", patterned("^[0-9]+$", "12"), List.of("-=\"-\":invalid")),
            Arguments.of("every candidate matching", patterned(".*", "\"anything\""),
                  List.of("anything=\"anything\":valid")),
            Arguments.of("unreadable pattern", patterned("[", "\"x\""), List.of()),
            Arguments.of("nothing to partition", Schemas.scalar("string"), List.of()));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("partitions")
   void designsOneRepresentativePerPartition(String partition, SchemaSpec field, List<String> expected) {
      assertEquals(expected,
            algorithm.values(field).stream().map(
                  value -> value.caseName() + "=" + value.value().json() + ":" + (value.valid() ? "valid" : "invalid"))
                  .toList());
   }

   @Test
   void isEquivalencePartitionsVersion1() {
      assertEquals(new AlgorithmRef("equivalence.partitions", 1), algorithm.reference());
   }
}
