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

   @Test
   void nothingWrittenAsksEveryGap() {
      assertEquals(List.of(AMOUNT, LABEL, CHANGE), WrittenAiOutputs.none().unwritten(List.of(AMOUNT, LABEL, CHANGE)));
   }

   @Test
   void theSameGapsAreNeverAskedAgainAndTakeTheirWrittenAnswers() {
      List<ValueField> gaps = List.of(AMOUNT, LABEL, CHANGE);
      WrittenAiOutputs written = WrittenAiOutputs.none().with(gaps,
            List.of(answer("120.00"), Optional.empty(), answer("80.00")));

      assertEquals(List.of(), written.unwritten(gaps));
      assertEquals(Map.of(AMOUNT.path(), answer("120.00").orElseThrow()), written.operations().get(0).answers());
      assertEquals(List.of(answer("120.00"), Optional.empty(), answer("80.00")),
            written.answers(gaps, List.of(), List.of()));
   }

   @Test
   void onlyTheChangedOperationIsAskedAndItsAnswersReplaceTheFormer() {
      WrittenAiOutputs written = WrittenAiOutputs.none().with(List.of(AMOUNT, LABEL, CHANGE),
            List.of(answer("120.00"), answer("\"Hail\""), answer("80.00")));
      ValueField bounded = number(UPDATE, "amount", "500");
      List<ValueField> changed = List.of(AMOUNT, LABEL, bounded);

      List<ValueField> asked = written.unwritten(changed);

      assertEquals(List.of(bounded), asked);
      assertEquals(List.of(answer("120.00"), answer("\"Hail\""), answer("450.00")),
            written.answers(changed, asked, List.of(answer("450.00"))));
      WrittenAiOutputs next = written.with(asked, List.of(answer("450.00")));
      assertEquals(List.of(), next.unwritten(changed));
      assertEquals(List.of(CHANGE), next.unwritten(List.of(AMOUNT, LABEL, CHANGE)));
   }

   @Test
   void aGapAddedToAnOperationAsksTheWholeOperationAgain() {
      WrittenAiOutputs written = WrittenAiOutputs.none().with(List.of(AMOUNT), List.of(answer("120.00")));

      assertEquals(List.of(AMOUNT, LABEL), written.unwritten(List.of(AMOUNT, LABEL)));
   }

   @Test
   void aGapAskedButLeftUnansweredHasNoAnswer() {
      List<ValueField> gaps = List.of(AMOUNT, LABEL);

      assertEquals(List.of(answer("120.00"), Optional.empty()),
            WrittenAiOutputs.none().answers(gaps, gaps, List.of(answer("120.00"))));
   }

   @Test
   void theLastOutputOfAnOperationIsKept() {
      OperationPrint print = WrittenAiOutputs.none().with(List.of(AMOUNT), List.of(answer("1.00"))).operations().get(0)
            .print();
      WrittenAiOutputs written = new WrittenAiOutputs(
            List.of(new AnsweredOperation(print, Map.of(AMOUNT.path(), new GapAnswer("1.00", COPILOT))),
                  new AnsweredOperation(print, Map.of(AMOUNT.path(), new GapAnswer("2.00", COPILOT)))));

      assertEquals(List.of(answer("2.00")), written.answers(List.of(AMOUNT), List.of(), List.of()));
   }

   @Test
   void thePrintOfAnOperationChangesWithTheSchemaOfItsGaps() {
      assertEquals(OperationPrint.of(UPDATE, List.of(CHANGE)), OperationPrint.of(UPDATE, List.of(CHANGE, AMOUNT)));
      assertNotEquals(OperationPrint.of(UPDATE, List.of(CHANGE)),
            OperationPrint.of(UPDATE, List.of(number(UPDATE, "amount", "500"))));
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
