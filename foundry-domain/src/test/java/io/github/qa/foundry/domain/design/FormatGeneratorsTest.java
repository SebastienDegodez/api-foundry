package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.math.BigDecimal;
import java.math.BigInteger;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * Property tests of {@code generators.format} v1 (PRD §9), each property
 * checked on the values of many seeds: combinatorial_economy of the test plan.
 */
class FormatGeneratorsTest {
   private static final int SEEDS = 200;

   static Stream<Seed> seeds() {
      return IntStream.range(0, SEEDS).mapToObj(seed -> new Seed(Integer.toString(4211 + seed)));
   }

   @ParameterizedTest
   @MethodSource("seeds")
   void anIbanIsFrenchWithAValidMod97KeyAndRibKey(Seed seed) {
      String iban = text(seed, ValueLanguage.FR, "iban", text()).replace(" ", "");

      assertTrue(iban.matches("FR\\d{25}"), iban);
      String moved = iban.substring(4) + "1527" + iban.substring(2, 4);
      assertEquals(1, new BigInteger(moved).mod(BigInteger.valueOf(97)).intValue(), iban);
      String bban = iban.substring(4);
      long rib = 89L * Long.parseLong(bban.substring(0, 5)) + 15L * Long.parseLong(bban.substring(5, 10))
            + 3L * Long.parseLong(bban.substring(10, 21)) + Long.parseLong(bban.substring(21));
      assertEquals(0, rib % 97, iban);
   }

   @ParameterizedTest
   @MethodSource("seeds")
   void aSirenAndASiretHaveAValidLuhnKey(Seed seed) {
      String siren = text(seed, ValueLanguage.FR, "siren", text());
      String siret = text(seed, ValueLanguage.FR, "company_siret", text());

      assertTrue(siren.matches("\\d{3} \\d{3} \\d{3}"), siren);
      assertTrue(siret.matches("\\d{3} \\d{3} \\d{3} \\d{5}"), siret);
      assertTrue(luhnValid(siren.replace(" ", "")), siren);
      assertTrue(luhnValid(siret.replace(" ", "")), siret);
      assertTrue(luhnValid(siret.replace(" ", "").substring(0, 9)), siret);
   }

   @ParameterizedTest
   @MethodSource("seeds")
   void anEmailIsOfTheExampleDomain(Seed seed) {
      assertTrue(text(seed, ValueLanguage.FR, "contact", text("email")).matches("[a-z]+\\.[a-z]+@example\\.com"));
      assertTrue(text(seed, ValueLanguage.EN, "customerEmail", text()).matches("[a-z]+\\.[a-z]+@example\\.com"));
   }

   @ParameterizedTest
   @MethodSource("seeds")
   void reservedRangesAreUsedForPhonesAndAddresses(Seed seed) {
      assertTrue(text(seed, ValueLanguage.FR, "phone", text()).matches("\\+33 1 99 00 \\d{2} \\d{2}"));
      assertTrue(text(seed, ValueLanguage.EN, "phone_number", text()).matches("\\+1 202 555 01\\d{2}"));
      String ip = text(seed, ValueLanguage.FR, "host", text("ipv4"));
      assertTrue(ip.matches("192\\.0\\.2\\.\\d+"), ip);
      int last = Integer.parseInt(ip.substring("192.0.2.".length()));
      assertTrue(last >= 1 && last <= 254, ip);
      assertTrue(text(seed, ValueLanguage.FR, "link", text("uri")).matches("https://example\\.com/link/\\d{4}"));
   }

   @ParameterizedTest
   @MethodSource("seeds")
   void aPostalCodeFollowsTheLanguage(Seed seed) {
      String french = text(seed, ValueLanguage.FR, "postal_code", text());
      String american = text(seed, ValueLanguage.EN, "zipCode", text());

      assertTrue(french.matches("\\d{5}"), french);
      int department = Integer.parseInt(french.substring(0, 2));
      assertTrue(department >= 1 && department <= 95 && department != 20, french);
      assertTrue(american.matches("[1-9]\\d{4}"), american);
   }

   @ParameterizedTest
   @MethodSource("seeds")
   void namesCountryAndCurrencyFollowTheLanguage(Seed seed) {
      assertTrue(ValueLanguage.FR.names().first().contains(text(seed, ValueLanguage.FR, "firstName", text())));
      assertTrue(ValueLanguage.EN.names().last().contains(text(seed, ValueLanguage.EN, "last_name", text())));
      assertEquals("FR", text(seed, ValueLanguage.FR, "country", text()));
      assertEquals("USD", text(seed, ValueLanguage.EN, "currency", text()));
   }

   @ParameterizedTest
   @MethodSource("seeds")
   void aUuidIsOfVersion4AndDatesFallInTheWindow(Seed seed) {
      UUID uuid = UUID.fromString(text(seed, ValueLanguage.FR, "id", text("uuid")));
      String date = text(seed, ValueLanguage.FR, "day", text("date"));
      String dateTime = text(seed, ValueLanguage.FR, "at", text("date-time"));

      assertEquals(4, uuid.version());
      assertEquals(2, uuid.variant());
      assertTrue(date.matches("2026-\\d{2}-\\d{2}"), date);
      assertTrue(dateTime.matches("2026-\\d{2}-\\d{2}T(0[89]|1[0-7]):(00|15|30|45):00Z"), dateTime);
   }

   static Stream<Arguments> patterns() {
      List<String> patterns = List.of("^ORD-[0-9]{6}$", "[A-Z]{2}\\d{3,5}", "(abc|de)+x?", "^[^0-9]{4}$",
            "\\w+@\\w{2,}\\.com", "a.b*c{2,}", "(?:FR|BE)-[a-f\\d]{1,3}", "x\\.y\\-z\\s\\t", "^a+?b{2,}+[a-]{3}$");
      return seeds().limit(25).flatMap(seed -> patterns.stream().map(pattern -> Arguments.of(seed, pattern)));
   }

   @ParameterizedTest
   @MethodSource("patterns")
   void aTextMatchesItsPattern(Seed seed, String pattern) {
      String value = text(seed, ValueLanguage.FR, "reference", withPattern(pattern));

      assertTrue(Pattern.compile(pattern).matcher(value).find(), pattern + " " + value);
   }

   @Test
   void aRepetitionDrawsItsCountWithinItsBounds() {
      Set<String> codes = seeds().map(seed -> text(seed, ValueLanguage.FR, "code", withPattern("^a?b*c+$")))
            .collect(Collectors.toSet());

      codes.forEach(code -> assertTrue(code.matches("a?b{0,3}c{1,4}"), code));
      assertTrue(codes.stream().anyMatch(code -> code.startsWith("a")), "a? writes a sometimes");
      assertTrue(codes.stream().anyMatch(code -> !code.startsWith("a")), "a? leaves a out sometimes");
      assertTrue(codes.stream().anyMatch(code -> !code.contains("b")), "b* writes no b sometimes");
      assertTrue(codes.stream().anyMatch(code -> code.contains("bbb")), "b* writes up to three b");
      assertTrue(codes.stream().anyMatch(code -> code.contains("cccc")), "c+ writes up to four c");
   }

   @Test
   void aPatternTakesPrecedenceOverTheFormatAndTheName() {
      SchemaSpec schema = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType("string", "email"), SchemaMembers.none()),
            new SchemaConstraints(NumericRange.none(), Optional.of("^ORD-[0-9]{6}$")));

      assertTrue(text(new Seed("4211"), ValueLanguage.FR, "iban", schema).matches("ORD-\\d{6}"));
   }

   @Test
   void anUnreadablePatternGivesNoValue() {
      List<String> unreadable = List.of("(?=a)b", "(a)\\1", "\\bword", "\\p{L}+", "[a-", "a{2", "*a", "a{3,1}",
            "[^\\w\\s]", "(ab");

      unreadable.forEach(pattern -> assertEquals(Optional.empty(),
            generate(new Seed("4211"), ValueLanguage.FR, "code", withPattern(pattern)), pattern));
   }

   @Test
   void aRepetitionTooLongForAnExampleIsBoundedOrGivesNoValue() {
      Seed seed = new Seed("4211");

      assertTrue(text(seed, ValueLanguage.FR, "code", withPattern("^a{0,2147483647}$")).matches("a{0,1000}"));
      assertTrue(text(seed, ValueLanguage.FR, "code", withPattern("^[0-9]{2,2000000000}$")).matches("\\d{2,1000}"));
      List.of("a{1001}", "(?:(?:(?:a{1000}){1000}){1000}){1000}").forEach(pattern -> assertEquals(Optional.empty(),
            generate(seed, ValueLanguage.FR, "code", withPattern(pattern)), pattern));
   }

   static Stream<Arguments> ranges() {
      return Stream.of(Arguments.of("number", "0.01", false, "999.99", false, null),
            Arguments.of("number", "0", true, "10", true, "2.5"),
            Arguments.of("integer", "-5", false, null, false, "3"),
            Arguments.of("integer", null, false, "7", true, null),
            Arguments.of("number", null, false, null, false, null),
            Arguments.of("integer", "10", false, "10", false, null),
            Arguments.of("number", "1.005", false, "1.02", false, null));
   }

   @ParameterizedTest
   @MethodSource("ranges")
   void aNumberRespectsItsBoundsAndStep(String type, String minimum, boolean exclusiveMinimum, String maximum,
         boolean exclusiveMaximum, String multipleOf) {
      NumericRange range = new NumericRange(bound(minimum, exclusiveMinimum), bound(maximum, exclusiveMaximum),
            Optional.ofNullable(multipleOf).map(BigDecimal::new));
      BigDecimal step = Optional.ofNullable(multipleOf).map(BigDecimal::new)
            .orElse(new BigDecimal("integer".equals(type) ? "1" : "0.01"));

      seeds().forEach(seed -> {
         String json = generate(seed, ValueLanguage.FR, "amount", number(type, range)).orElseThrow().value().json();
         BigDecimal value = new BigDecimal(json);
         range.minimum()
               .ifPresent(bound -> assertTrue(
                     bound.exclusive() ? value.compareTo(bound.value()) > 0 : value.compareTo(bound.value()) >= 0,
                     json));
         range.maximum()
               .ifPresent(bound -> assertTrue(
                     bound.exclusive() ? value.compareTo(bound.value()) < 0 : value.compareTo(bound.value()) <= 0,
                     json));
         assertEquals(0, value.remainder(step).signum(), json);
         assertEquals("integer".equals(type), !json.contains("."), json);
      });
   }

   @Test
   void aNumberWithoutBoundsSpansOneHundredStepsFromOne() {
      seeds().forEach(seed -> {
         BigDecimal value = new BigDecimal(
               generate(seed, ValueLanguage.FR, "count", number("integer", NumericRange.none())).orElseThrow().value()
                     .json());
         assertTrue(value.compareTo(BigDecimal.ONE) >= 0 && value.compareTo(BigDecimal.valueOf(100)) <= 0);
      });
   }

   @Test
   void anEmptyRangeOrAFractionalIntegerStepGivesNoValue() {
      NumericRange empty = new NumericRange(bound("5", true), bound("5", false), Optional.empty());
      NumericRange fractional = new NumericRange(Optional.empty(), Optional.empty(),
            Optional.of(new BigDecimal("0.5")));

      assertEquals(Optional.empty(), generate(new Seed("4211"), ValueLanguage.FR, "n", number("integer", empty)));
      assertEquals(Optional.empty(), generate(new Seed("4211"), ValueLanguage.FR, "n", number("integer", fractional)));
      assertEquals(Optional.empty(), generate(new Seed("4211"), ValueLanguage.FR, "n", number("boolean", empty)));
   }

   @Test
   void aStepThatIsNotPositiveGivesNoValue() {
      List.of("0", "-0.5")
            .forEach(step -> assertEquals(Optional.empty(),
                  generate(new Seed("4211"), ValueLanguage.FR, "amount", number("number",
                        new NumericRange(bound("1", false), bound("10", false), Optional.of(new BigDecimal(step))))),
                  step));
   }

   @Test
   void aNameOrFormatGivesTextOnlyToAStringOrAnUntypedField() {
      Seed seed = new Seed("4211");
      SchemaSpec untyped = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType(null, null), SchemaMembers.none()));

      assertTrue(text(seed, ValueLanguage.FR, "email", untyped).endsWith("@example.com"));
      assertTrue(generate(seed, ValueLanguage.FR, "phone", number("integer", NumericRange.none())).orElseThrow().value()
            .json().matches("\\d+"));
      assertEquals(Optional.empty(), generate(seed, ValueLanguage.FR, "email", number("boolean", NumericRange.none())));
   }

   @Test
   void aTeamLanguageOfFrIsFrenchAndAnyOtherEnglish() {
      assertEquals(ValueLanguage.FR, ValueLanguage.of("fr"));
      assertEquals(ValueLanguage.EN, ValueLanguage.of("en"));
      assertEquals("EUR", ValueLanguage.FR.currency());
      assertEquals("US", ValueLanguage.EN.country());
   }

   @Test
   void aFieldItDoesNotRecogniseGetsNoValue() {
      assertEquals(Optional.empty(), generate(new Seed("4211"), ValueLanguage.FR, "label", text()));
      assertEquals(Optional.empty(), generate(new Seed("4211"), ValueLanguage.FR, "label", text("binary")));
   }

   @Test
   void aGeneratedValueIsAJsonStringWithItsOrigin() {
      ResolvedValue email = generate(new Seed("4211"), ValueLanguage.FR, "email", text()).orElseThrow();

      assertTrue(email.value().json().startsWith("\"") && email.value().json().endsWith("@example.com\""));
      assertEquals(new ValueOrigin(ValueRank.GENERATORS, "generators.format v1"), email.origin());
      assertEquals(ValueRank.GENERATORS,
            new FormatGenerators(new Seed("4211"), ValueLanguage.FR, new SeededDrawSource()).rank());
   }

   @Test
   void theSameSeedGivesTheSameValuesAndAnotherSeedOthers() {
      List<String> fields = List.of("iban", "email", "siret", "phone");

      List<String> first = fields.stream().map(name -> text(new Seed("4211"), ValueLanguage.FR, name, text())).toList();
      List<String> again = fields.stream().map(name -> text(new Seed("4211"), ValueLanguage.FR, name, text())).toList();
      List<String> other = fields.stream().map(name -> text(new Seed("4212"), ValueLanguage.FR, name, text())).toList();

      assertEquals(first, again);
      assertNotEquals(first, other);
   }

   @Test
   void theSameSeedGivesOtherValuesToOtherFields() {
      Seed seed = new Seed("4211");
      FormatGenerators generators = new FormatGenerators(seed, ValueLanguage.FR, new SeededDrawSource());
      ValueField order = new ValueField(new OperationKey("POST /orders"), ValuePath.requestBody().property("iban"),
            "iban", text(), Optional.empty());
      ValueField refund = new ValueField(new OperationKey("POST /refunds"), ValuePath.requestBody().property("iban"),
            "iban", text(), Optional.empty());
      ValueField nested = new ValueField(new OperationKey("POST /orders"),
            ValuePath.requestBody().property("payment").property("iban"), "iban", text(), Optional.empty());

      assertNotEquals(generators.valueOf(order), generators.valueOf(refund));
      assertNotEquals(generators.valueOf(order), generators.valueOf(nested));
   }

   /** The Luhn check written from its definition, apart from the generator's. */
   private static boolean luhnValid(String digits) {
      int sum = 0;
      boolean doubled = false;
      for (int index = digits.length() - 1; index >= 0; index--) {
         int digit = Character.getNumericValue(digits.charAt(index));
         if (doubled) {
            digit = digit * 2 > 9 ? digit * 2 - 9 : digit * 2;
         }
         sum += digit;
         doubled = !doubled;
      }
      return sum % 10 == 0;
   }

   private static String text(Seed seed, ValueLanguage language, String name, SchemaSpec schema) {
      String json = generate(seed, language, name, schema).orElseThrow(() -> new AssertionError(name)).value().json();
      return Pattern.compile("\\\\u([0-9a-f]{4})").matcher(json.substring(1, json.length() - 1))
            .replaceAll(escape -> Character.toString(Integer.parseInt(escape.group(1), 16)));
   }

   private static Optional<ResolvedValue> generate(Seed seed, ValueLanguage language, String name, SchemaSpec schema) {
      return new FormatGenerators(seed, language, new SeededDrawSource()).valueOf(new ValueField(
            new OperationKey("POST /orders"), ValuePath.requestBody().property(name), name, schema, Optional.empty()));
   }

   private static SchemaSpec text() {
      return text(null);
   }

   private static SchemaSpec text(String format) {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType("string", format), SchemaMembers.none()));
   }

   private static SchemaSpec withPattern(String pattern) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()),
            new SchemaConstraints(NumericRange.none(), Optional.of(pattern)));
   }

   private static SchemaSpec number(String type, NumericRange range) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), SchemaMembers.none()),
            new SchemaConstraints(range, Optional.empty()));
   }

   private static Optional<NumericBound> bound(String value, boolean exclusive) {
      return Optional.ofNullable(value).map(text -> new NumericBound(new BigDecimal(text), exclusive));
   }
}
