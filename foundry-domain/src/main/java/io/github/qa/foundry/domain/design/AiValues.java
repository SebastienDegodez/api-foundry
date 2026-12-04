package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * Rank 6 of PRD §9, the AI a team space allows (E4.5): the accepted answer of a
 * gap, origin {@code ai <provider> <model>}, naming the skill it applied when
 * it applied one (E4.1); nothing for any other field, so the AI only fills a
 * gap (principle 2). Pure: its answers are given when it is built
 * ({@link ValueGaps#filled}), so the same answers give the same examples.
 */
public final class AiValues implements ValueSource {
   private final GapAnswers answers;

   AiValues(GapAnswers answers) {
      this.answers = answers;
   }

   @Override
   public ValueRank rank() {
      return ValueRank.AI;
   }

   /** How many gaps got an accepted answer. */
   int accepted() {
      return answers.count();
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      return answers.of(field.address());
   }
}
