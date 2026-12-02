package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.Schemas.bounded;
import static io.github.qa.foundry.domain.design.Schemas.exclusive;
import static io.github.qa.foundry.domain.design.Schemas.inclusive;
import static io.github.qa.foundry.domain.design.Schemas.lengths;
import static io.github.qa.foundry.domain.design.Schemas.patterned;
import static io.github.qa.foundry.domain.design.Schemas.scalar;
import static io.github.qa.foundry.domain.design.Schemas.withExample;
import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * Whether a schema accepts a value, as a response field reusing its request's
 * value and a numbered path parameter ask it (E1.8, PRD §5): its type, its
 * enumeration, its range, its known format, its pattern and its length.
 */
class SchemaAcceptanceTest {
   static Stream<Arguments> values() {
      return Stream.of(Arguments.of("a string takes a JSON string", scalar("string"), "\"abc\"", true),
            Arguments.of("a string refuses a number", scalar("string"), "4", false),
            Arguments.of("an untyped schema takes a number", scalar(null), "4", true),
            Arguments.of("an integer takes a whole number", scalar("integer"), "4", true),
            Arguments.of("an integer refuses a text", scalar("integer"), "\"abc\"", false),
            Arguments.of("an integer refuses a decimal", scalar("integer"), "4.5", false),
            Arguments.of("a number takes a decimal", scalar("number"), "4.5", true),
            Arguments.of("a boolean takes true", scalar("boolean"), "true", true),
            Arguments.of("a boolean refuses a text", scalar("boolean"), "\"true\"", false),
            Arguments.of("an object takes an object", scalar("object"), "{}", true),
            Arguments.of("a minimum takes itself", bounded("integer", inclusive("1"), inclusive("2")), "1", true),
            Arguments.of("a maximum takes itself", bounded("integer", inclusive("1"), inclusive("2")), "2", true),
            Arguments.of("a maximum refuses one more", bounded("integer", inclusive("1"), inclusive("2")), "3", false),
            Arguments.of("a minimum refuses one less", bounded("integer", inclusive("1"), inclusive("2")), "0", false),
            Arguments.of("an exclusive minimum refuses itself", bounded("integer", exclusive("1"), null), "1", false),
            Arguments.of("an enumeration refuses another value", onlyA(), "\"A-2\"", false),
            Arguments.of("an enumeration takes its own", onlyA(), "\"A\"", true),
            Arguments.of("a uuid takes a uuid", formatted("uuid"), "\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23\"", true),
            Arguments.of("a uuid refuses a numbered uuid", formatted("uuid"),
                  "\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23-2\"", false),
            Arguments.of("a date takes a date", formatted("date"), "\"2026-03-14\"", true),
            Arguments.of("a date refuses a numbered date", formatted("date"), "\"2026-03-14-2\"", false),
            Arguments.of("a date-time takes a UTC time", formatted("date-time"), "\"2026-03-14T09:30:00Z\"", true),
            Arguments.of("a date-time takes an offset", formatted("date-time"), "\"2026-03-14T09:30:00.5+01:00\"",
                  true),
            Arguments.of("a date-time refuses a numbered one", formatted("date-time"), "\"2026-03-14T09:30:00Z-2\"",
                  false),
            Arguments.of("an email takes an address", formatted("email"), "\"lea.durand@example.com\"", true),
            Arguments.of("an email refuses a name", formatted("email"), "\"lea\"", false),
            Arguments.of("a uri takes an address", formatted("uri"), "\"https://example.com/orders\"", true),
            Arguments.of("a uri refuses a word", formatted("uri"), "\"orders\"", false),
            Arguments.of("an ipv4 takes an address", formatted("ipv4"), "\"192.0.2.10\"", true),
            Arguments.of("an ipv4 refuses a numbered one", formatted("ipv4"), "\"192.0.2.10-2\"", false),
            Arguments.of("an ipv4 refuses a part above 255", formatted("ipv4"), "\"192.0.2.256\"", false),
            Arguments.of("an unknown format judges nothing", formatted("color"), "\"blue\"", true),
            Arguments.of("a pattern takes a match", patterned("^ORD-[0-9]{3}$", null), "\"ORD-104\"", true),
            Arguments.of("a pattern refuses a numbered match", patterned("^ORD-[0-9]{3}$", null), "\"ORD-104-2\"",
                  false),
            Arguments.of("an unreadable pattern judges nothing", patterned("[", null), "\"x\"", true),
            Arguments.of("a length takes its minimum", lengths(2, 3), "\"ab\"", true),
            Arguments.of("a length takes its maximum", lengths(2, 3), "\"abc\"", true),
            Arguments.of("a length refuses one less", lengths(2, 3), "\"a\"", false),
            Arguments.of("a length refuses one more", lengths(2, 3), "\"abcd\"", false),
            Arguments.of("no length takes any text", lengths(null, null), "\"\"", true));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("values")
   void acceptsOnlyTheValuesItsSchemaAdmits(String rule, SchemaSpec schema, String json, boolean accepted) {
      assertEquals(accepted, schema.accepts(new ExampleValue(json)));
   }

   @Test
   void anEnumerationOfNumbersTakesItsNumber() {
      SchemaSpec sizes = new SchemaSpec(
            new DeclaredValues(Optional.empty(), new EnumeratedValues(List.of(new ExampleValue("36")))),
            new SchemaStructure(SchemaType.of("integer"), SchemaMembers.none()));

      assertEquals(List.of(true, false),
            Stream.of("36", "37").map(json -> sizes.accepts(new ExampleValue(json))).toList());
   }

   private static SchemaSpec onlyA() {
      return new SchemaSpec(
            new DeclaredValues(Optional.empty(), new EnumeratedValues(List.of(new ExampleValue("\"A\"")))),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));
   }

   private static SchemaSpec formatted(String format) {
      return withExample("string", format, null);
   }
}
