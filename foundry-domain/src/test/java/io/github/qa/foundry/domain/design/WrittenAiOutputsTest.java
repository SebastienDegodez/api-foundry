package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.math.BigDecimal;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * E1.7, 2nd sentence: the AI outputs written once are taken again, and only an
 * operation never answered, or changed since, is asked. Outcomes through a
 * whole generation are proven by ai-output-reuse.feature.
 */
class WrittenAiOutputsTest {
   private static final OperationKey CREATE = new OperationKey("POST /claims");
   private static final OperationKey UPDATE = new OperationKey("PATCH /claims/{id}");
   private static final ValueOrigin COPILOT = ValueOrigin.suggestedBy(new AiProvider("copilot-cli"), "gpt-4.1");
   private static final ValueField AMOUNT = number(CREATE, "amount", null);
   private static final ValueField LABEL = text(CREATE, "label");
   private static final ValueField CHANGE = number(UPDATE, "amount", null);
   private static final AskedWith WITH = new AskedWith("gpt-4.1", List.of("claims-tone@abc1234"));

   @Test
   void nothingWrittenAsksEveryGap() {
      assertEquals(List.of(AMOUNT, LABEL, CHANGE),
            WrittenAiOutputs.none().unwritten(List.of(AMOUNT, LABEL, CHANGE), WITH));
   }

   @Test
   void theSameGapsAreNeverAskedAgainAndTakeTheirWrittenAnswers() {
      List<ValueField> gaps = List.of(AMOUNT, LABEL, CHANGE);
      WrittenAiOutputs written = WrittenAiOutputs.none().with(gaps, WITH,
            List.of(answer("120.00"), Optional.empty(), answer("80.00")));

      assertEquals(List.of(), written.unwritten(gaps, WITH));
      assertEquals(Map.of(AMOUNT.path(), answer("120.00").orElseThrow()), written.operations().get(0).answers());
      assertEquals(List.of(answer("120.00"), Optional.empty(), answer("80.00")),
            written.answers(gaps, WITH, List.of(), List.of()));
   }

   @Test
   void onlyTheChangedOperationIsAskedAndItsAnswersReplaceTheFormer() {
      WrittenAiOutputs written = WrittenAiOutputs.none().with(List.of(AMOUNT, LABEL, CHANGE), WITH,
            List.of(answer("120.00"), answer("\"Hail\""), answer("80.00")));
      ValueField bounded = number(UPDATE, "amount", "500");
      List<ValueField> changed = List.of(AMOUNT, LABEL, bounded);

      List<ValueField> asked = written.unwritten(changed, WITH);

      assertEquals(List.of(bounded), asked);
      assertEquals(List.of(answer("120.00"), answer("\"Hail\""), answer("450.00")),
            written.answers(changed, WITH, asked, List.of(answer("450.00"))));
      WrittenAiOutputs next = written.with(asked, WITH, List.of(answer("450.00")));
      assertEquals(List.of(), next.unwritten(changed, WITH));
      assertEquals(List.of(CHANGE), next.unwritten(List.of(AMOUNT, LABEL, CHANGE), WITH));
   }

   @Test
   void aGapAddedToAnOperationAsksTheWholeOperationAgain() {
      WrittenAiOutputs written = WrittenAiOutputs.none().with(List.of(AMOUNT), WITH, List.of(answer("120.00")));

      assertEquals(List.of(AMOUNT, LABEL), written.unwritten(List.of(AMOUNT, LABEL), WITH));
   }

   @Test
   void anotherModelOrAChangedSkillAsksEveryOperationAgain() {
      List<ValueField> gaps = List.of(AMOUNT, CHANGE);
      WrittenAiOutputs written = WrittenAiOutputs.none().with(gaps, WITH, List.of(answer("120.00"), answer("80.00")));

      assertEquals(gaps, written.unwritten(gaps, new AskedWith("gpt-5", WITH.skills())));
      assertEquals(gaps, written.unwritten(gaps, new AskedWith(WITH.model(), List.of("claims-tone@def5678"))));
      assertEquals(List.of(Optional.empty(), Optional.empty()),
            written.answers(gaps, new AskedWith("gpt-5", WITH.skills()), List.of(), List.of()));
   }

   @Test
   void anAnswerTheSchemaRefusesIsNotWritten() {
      List<ValueField> gaps = List.of(AMOUNT, LABEL);

      WrittenAiOutputs written = WrittenAiOutputs.none().with(gaps, WITH,
            List.of(answer("\"not a number\""), answer("\"Hail\"")));

      assertEquals(Map.of(LABEL.path(), answer("\"Hail\"").orElseThrow()), written.operations().get(0).answers());
      assertEquals(List.of(), written.unwritten(gaps, WITH));
   }

   @Test
   void aGapAskedButLeftUnansweredHasNoAnswer() {
      List<ValueField> gaps = List.of(AMOUNT, LABEL);

      assertEquals(List.of(answer("120.00"), Optional.empty()),
            WrittenAiOutputs.none().answers(gaps, WITH, gaps, List.of(answer("120.00"))));
   }

   @Test
   void theLastOutputOfAnOperationIsKept() {
      OperationPrint print = WrittenAiOutputs.none().with(List.of(AMOUNT), WITH, List.of(answer("1.00"))).operations()
            .get(0).print();
      WrittenAiOutputs written = new WrittenAiOutputs(
            List.of(new AnsweredOperation(print, Map.of(AMOUNT.path(), new GapAnswer("1.00", COPILOT))),
                  new AnsweredOperation(print, Map.of(AMOUNT.path(), new GapAnswer("2.00", COPILOT)))));

      assertEquals(List.of(answer("2.00")), written.answers(List.of(AMOUNT), WITH, List.of(), List.of()));
   }

   @Test
   void thePrintOfAnOperationChangesWithTheSchemaOfItsGaps() {
      assertEquals(OperationPrint.of(UPDATE, List.of(CHANGE), WITH),
            OperationPrint.of(UPDATE, List.of(CHANGE, AMOUNT), WITH));
      assertNotEquals(OperationPrint.of(UPDATE, List.of(CHANGE), WITH),
            OperationPrint.of(UPDATE, List.of(number(UPDATE, "amount", "500")), WITH));
      assertThrows(IllegalArgumentException.class, () -> new OperationPrint(UPDATE, "not a digest"));
   }

   private static Optional<GapAnswer> answer(String json) {
      return Optional.of(new GapAnswer(json, COPILOT));
   }

   private static ValueField number(OperationKey operation, String name, String maximum) {
      return new ValueField(operation, ValuePath.requestBody().property(name), name, new SchemaSpec(
            DeclaredValues.none(), new SchemaStructure(SchemaType.of("number"), SchemaMembers.none()),
            new SchemaConstraints(new NumericRange(Optional.empty(),
                  Optional.ofNullable(maximum).map(BigDecimal::new).map(NumericBound::inclusive), Optional.empty()),
                  new TextConstraints(LengthRange.none(), Optional.empty()))),
            Optional.empty());
   }

   private static ValueField text(OperationKey operation, String name) {
      return new ValueField(operation, ValuePath.requestBody().property(name), name,
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())),
            Optional.empty());
   }
}
