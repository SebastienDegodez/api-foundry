package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.math.BigDecimal;
import java.util.List;
import java.time.Duration;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * Rank 6 of PRD §9 (E4.5): which fields are gaps the AI is asked about, which
 * of its answers a field accepts, and where its values and the generators'
 * guesses stand in the chain. Outcomes through a whole generation are proven by
 * ai-gap-filling.feature.
 */
class AiGapsTest {
   private static final ValueResolution RANKS_ONE_TO_FIVE = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());
   private static final ValueOrigin COPILOT = ValueOrigin.suggestedBy(new AiProvider("copilot-cli"), "gpt-4.1");
   private static final ValueOrigin GENERATED = new ValueOrigin(ValueRank.GENERATORS, "generators.format v1");

   @Test
   void aNumberWithoutMaximumIsStillGuessedByTheGeneratorsWithoutAi() {
      Optional<ResolvedValue> guessed = RANKS_ONE_TO_FIVE.resolve(number("price", "0.50", null, "0.50"));

      assertEquals(Optional.of(GENERATED), guessed.map(ResolvedValue::origin));
   }

   @Test
   void theGapsAreTheScalarFieldsRanksOneToFiveLeaveOrOnlyGuessOnceEach() {
      ValueGaps gaps = new ValueGaps();
      ValueResolution resolution = RANKS_ONE_TO_FIVE.with(gaps);
      ValueField price = number("price", "0.50", null, "0.50");

      List.of(price, number("quantity", "1", "10", null), text("label"), text("email"), object("pastry"), price,
            declared("name", "\"Millefeuille\"")).forEach(resolution::resolve);

      assertEquals(List.of(price.address(), text("label").address()),
            gaps.fields().stream().map(ValueField::address).toList());
   }

   @Test
   void theAiFillsAGapBeforeTheGeneratorsGuessAndNeverAFieldAnEarlierRankGives() {
      ValueGaps gaps = new ValueGaps();
      ValueField price = number("price", "0.50", null, "0.50");
      ValueField bounded = number("quantity", "1", "10", null);
      List.of(price, bounded).forEach(RANKS_ONE_TO_FIVE.with(gaps)::resolve);

      ValueResolution withAi = RANKS_ONE_TO_FIVE.with(gaps.filled(COPILOT, List.of(Optional.of("12.50"))));

      assertEquals(Optional.of(new ResolvedValue(new ExampleValue("12.50"), COPILOT)), withAi.resolve(price));
      assertEquals(Optional.of(GENERATED), withAi.resolve(bounded).map(ResolvedValue::origin));
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"12.50|true", "0.50|true", "0.25|false", "0|false", "\"12.50\"|false",
         "true|false", "{\"price\":12.50}|false", "[12.50]|false", "12.5 0|false"})
   void aNumberAcceptsOnlyAnAnswerItsSchemaAccepts(String answer, boolean accepted) {
      assertEquals(accepted, accepts(number("price", "0.50", null, "0.50"), answer));
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"\"ORD-104233\"|true", "\"ord-1\"|false", "\"ORD-104233\" , \"x\"|false",
         "\"ORD-\\\"104233\"|false", "42|false", "null|false"})
   void aTextAcceptsOnlyAJsonStringItsPatternAccepts(String answer, boolean accepted) {
      SchemaSpec schema = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()), new SchemaConstraints(
                  NumericRange.none(), new TextConstraints(LengthRange.none(), Optional.of("^ORD-[0-9]{6}$"))));

      assertEquals(accepted, accepts(field("reference", schema), answer));
   }

   @ParameterizedTest
   @ValueSource(strings = {"true", "false"})
   void aBooleanAcceptsTrueOrFalse(String answer) {
      SchemaSpec flag = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("boolean"), SchemaMembers.none()));

      assertTrue(accepts(field("available", flag), answer));
      assertFalse(accepts(field("available", flag), "\"" + answer + "\""));
   }

   @Test
   void anAnswerOfMoreThan512CharactersIsRefused() {
      ValueField label = text("label");

      assertTrue(accepts(label, "\"" + "a".repeat(510) + "\""));
      assertFalse(accepts(label, "\"" + "a".repeat(511) + "\""));
   }

   @ParameterizedTest(name = "{0} is refused before any arithmetic")
   @ValueSource(strings = {"1E+999999999", "1e-999999999", "5E+99999", "0.5e1000", "1E+99999999999"})
   void aNumberWithAnExponentOfMoreThanThreeDigitsIsRefusedAtOnce(String answer) {
      ValueField price = number("price", "0.50", null, "0.50");
      long started = System.nanoTime();

      boolean accepted = assertDoesNotThrow(() -> accepts(price, answer));

      assertFalse(accepted);
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(Duration.ofSeconds(1)) < 0,
            "the number was divided before being refused");
   }

   @Test
   void aNumberWithAnExponentOfThreeDigitsIsCheckedAsAnyOther() {
      ValueField price = number("price", "0.50", null, "0.50");

      assertTrue(accepts(price, "1.5E+2"));
      assertTrue(accepts(price, "1E+999"));
      assertFalse(accepts(price, "1E-999"));
   }

   @Test
   void theLeadingZerosOfAnExponentDoNotMakeItLonger() {
      ValueField price = number("price", "0.50", null, "0.50");

      assertTrue(accepts(price, "1.5E+0002"));
      assertTrue(accepts(price, "1E+000000999"));
   }

   @Test
   void aGapWithoutAnswerStaysAGap() {
      ValueGaps gaps = new ValueGaps();
      ValueField price = number("price", "0.50", null, "0.50");
      ValueField label = text("label");
      List.of(price, label).forEach(RANKS_ONE_TO_FIVE.with(gaps)::resolve);

      AiValues values = gaps.filled(COPILOT, List.of(Optional.empty()));

      assertEquals(Optional.empty(), values.valueOf(price));
      assertEquals(Optional.empty(), values.valueOf(label));
      assertEquals(ValueRank.AI, values.rank());
      assertEquals(ValueRank.AI, gaps.rank());
   }

   @Test
   void theAiOriginNamesItsProviderAndModel() {
      assertEquals(new ValueOrigin(ValueRank.AI, "ai copilot-cli gpt-4.1"), COPILOT);
   }

   @Test
   void theAiOriginOfAValueASkillShapedNamesTheSkillAndItsCommit() {
      assertEquals(new ValueOrigin(ValueRank.AI, "ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2"),
            ValueOrigin.suggestedBy(new AiProvider("copilot-cli"), "gpt-4.1", "payments-iban-rules@a41f9c2"));
   }

   @Test
   void eachAcceptedAnswerKeepsItsOwnOriginAndARefusedOneLeavesItsGap() {
      ValueGaps gaps = new ValueGaps();
      ValueField reference = text("reference");
      ValueField price = number("price", "0.50", null, "0.50");
      ValueField label = text("label");
      List.of(reference, price, label).forEach(RANKS_ONE_TO_FIVE.with(gaps)::resolve);
      ValueOrigin skill = ValueOrigin.suggestedBy(new AiProvider("copilot-cli"), "gpt-4.1", "acme-contract-numbers");

      AiValues values = gaps.filled(List.of(Optional.of(new GapAnswer("\"CT-2026-000123\"", skill)),
            Optional.of(new GapAnswer("12.25", COPILOT)), Optional.of(new GapAnswer("\"Eclair\"", COPILOT))));

      assertEquals(Optional.of(new ResolvedValue(new ExampleValue("\"CT-2026-000123\""), skill)),
            values.valueOf(reference));
      assertEquals(Optional.empty(), values.valueOf(price));
      assertEquals(Optional.of(new ResolvedValue(new ExampleValue("\"Eclair\""), COPILOT)), values.valueOf(label));
      assertEquals(new AiScore(2, 3), gaps.scoreOf(values));
   }

   @Test
   void tracesHoldAnAiValueOnlyWithAValueTheAiProposed() {
      ValueTrace generated = new ValueTrace(new ValuePath("request.body.name"),
            new ResolvedValue(new ExampleValue("\"Millefeuille\""), GENERATED));
      ValueTrace suggested = new ValueTrace(new ValuePath("request.body.price"),
            new ResolvedValue(new ExampleValue("12.50"), COPILOT));

      assertTrue(new ValueTraces(List.of(generated, suggested), List.of()).holdsAiValue());
      assertFalse(new ValueTraces(List.of(generated), List.of()).holdsAiValue());
   }

   @Test
   void theAiIsToldAGapsSchemaNeverItsValues() {
      SchemaSpec reference = new SchemaSpec(
            new DeclaredValues(Optional.of(new ExampleValue("\"ORD-1\"")),
                  new EnumeratedValues(List.of(new ExampleValue("\"secret\"")))),
            new SchemaStructure(new SchemaType("string", "uuid"), SchemaMembers.none()),
            new SchemaConstraints(NumericRange.none(),
                  new TextConstraints(new LengthRange(Optional.of(36), Optional.of(36)), Optional.of("^[a-f-]+$"))));

      assertEquals("{\"type\":\"string\",\"format\":\"uuid\",\"pattern\":\"^[a-f-]+$\",\"minLength\":36,"
            + "\"maxLength\":36}", reference.description());
      assertEquals("{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}",
            number("price", "0.50", null, "0.50").schema().description());
      assertEquals("{\"type\":\"integer\",\"minimum\":0,\"exclusiveMinimum\":true,\"maximum\":10,"
            + "\"exclusiveMaximum\":true}", exclusive().description());
   }

   @Test
   void theAiExamplesFileIsFlaggedForReview() {
      AiExamplesFile file = new AiExamplesFile(new ApiSlug("api-pastry-2.0"));

      assertEquals("examples/api-pastry-2.0.ai-examples.yaml", file.path());
      assertEquals("# Generated by AI, review needed\nkind: APIExamples\n", file.flagged("kind: APIExamples\n"));
   }

   private static boolean accepts(ValueField field, String answer) {
      ValueGaps gaps = new ValueGaps();
      gaps.valueOf(field);
      return gaps.filled(COPILOT, List.of(Optional.of(answer))).valueOf(field).isPresent();
   }

   private static SchemaSpec exclusive() {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("integer"), SchemaMembers.none()),
            new SchemaConstraints(
                  new NumericRange(Optional.of(new NumericBound(BigDecimal.ZERO, true)),
                        Optional.of(new NumericBound(BigDecimal.TEN, true))),
                  new TextConstraints(LengthRange.none(), Optional.empty())));
   }

   private static ValueField number(String name, String minimum, String maximum, String step) {
      SchemaSpec schema = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("number"), SchemaMembers.none()),
            new SchemaConstraints(
                  new NumericRange(Optional.ofNullable(minimum).map(BigDecimal::new).map(NumericBound::inclusive),
                        Optional.ofNullable(maximum).map(BigDecimal::new).map(NumericBound::inclusive),
                        Optional.ofNullable(step).map(BigDecimal::new)),
                  new TextConstraints(LengthRange.none(), Optional.empty())));
      return field(name, schema);
   }

   private static ValueField text(String name) {
      return field(name,
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())));
   }

   private static ValueField declared(String name, String example) {
      return field(name,
            new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue(example)), EnumeratedValues.none()),
                  new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())));
   }

   private static ValueField object(String name) {
      return field(name,
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"), SchemaMembers.none())));
   }

   private static ValueField field(String name, SchemaSpec schema) {
      return new ValueField(new OperationKey("POST /pastry"), ValuePath.requestBody().property(name), name, schema,
            Optional.empty());
   }
}
