package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.IntStream;

/**
 * The gaps of one design (E4.5, §9 rank 6): a source of rank 6 that answers
 * nothing and notes, once per {@link FieldAddress} and in the order the design
 * meets them, each scalar field it is asked about, which no rank before it
 * resolved. A design asks it only for a team space that allows the AI; the AI
 * is then asked about these fields, and its answers become the {@link AiValues}
 * of the next design ({@link #filled}).
 */
public final class ValueGaps implements ValueSource {
   private final Map<FieldAddress, ValueField> fields = new LinkedHashMap<>();

   @Override
   public ValueRank rank() {
      return ValueRank.AI;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      if (field.schema().isScalar()) {
         fields.putIfAbsent(field.address(), field);
      }
      return Optional.empty();
   }

   /** The gaps, in the order the design met them. */
   public List<ValueField> fields() {
      return List.copyOf(fields.values());
   }

   /**
    * The score of the call that gave these values: the gaps whose answer was
    * accepted, out of the gaps asked (§11 Audit).
    */
   public AiScore scoreOf(AiValues filled) {
      return new AiScore(filled.accepted(), fields.size());
   }

   /** The score of a call that answered nothing: none of the gaps asked. */
   public AiScore unanswered() {
      return new AiScore(0, fields.size());
   }

   /**
    * The AI's answers, one per gap in their order, as the values of rank 6 with
    * this origin: an answer is kept only when it is a JSON number, string or
    * boolean that the field's schema accepts ({@link ProposedValue}); any other
    * answer, or none, leaves its gap.
    */
   public AiValues filled(ValueOrigin origin, List<Optional<String>> answers) {
      List<ValueField> gaps = fields();
      return new AiValues(origin,
            new GapAnswers(IntStream.range(0, Math.min(gaps.size(), answers.size())).boxed()
                  .flatMap(index -> answers.get(index).map(ProposedValue::new)
                        .filter(proposed -> proposed.fits(gaps.get(index))).stream()
                        .map(proposed -> Map.entry(gaps.get(index).address(), proposed.value())))
                  .toList()));
   }
}
