package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;

/**
 * The number {@code generators.format} v1 only guesses: a {@code number} or
 * {@code integer} without maximum, whose side without bound spans one hundred
 * steps from the other, or from 1 ({@link NumberValues}). Asked after rank 6
 * ({@link ValueRank#GUESSES}), so that an AI the team space allows fills that
 * gap first (E4.5); without AI answer it is the value, the same as before, with
 * the origin {@code generators.format v1} and the same draws.
 */
final class GuessedNumbers implements ValueSource {
   private static final ValueOrigin ORIGIN = ValueOrigin.generatedBy(FormatGenerators.ALGORITHM);

   private final FieldDraws draws;

   GuessedNumbers(Seed seed, DrawSource source) {
      this.draws = new FieldDraws(seed, source);
   }

   @Override
   public ValueRank rank() {
      return ValueRank.GUESSES;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      SchemaSpec schema = field.schema();
      return Optional.of(schema).filter(unbounded -> unbounded.range().maximum().isEmpty())
            .flatMap(unbounded -> NumberValues.within(unbounded, draws.of(FormatGenerators.ALGORITHM, field)))
            .map(json -> new ResolvedValue(new ExampleValue(json), ORIGIN));
   }
}
