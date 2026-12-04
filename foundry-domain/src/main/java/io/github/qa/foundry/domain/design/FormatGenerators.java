package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;

/**
 * Rank 5 of PRD §9, {@code generators.format} v1: a realistic, fictitious value
 * from a string field's pattern, format or name ({@link TextValues}), or from a
 * number's range when it declares a maximum ({@link NumberValues}), as the v1
 * table of §9 lists them. Each value is made of draws keyed by the team's seed,
 * the algorithm and the field ({@link FieldDraws}), taken from the
 * {@link DrawSource} port, never from a clock: the same seed gives the same
 * values (§11 Reproductibilité). A field it does not recognise gets no value;
 * the next rank is asked.
 */
final class FormatGenerators implements ValueSource {
   static final AlgorithmRef ALGORITHM = new AlgorithmRef("generators.format", 1);
   private static final ValueOrigin ORIGIN = ValueOrigin.generatedBy(ALGORITHM);

   private final FieldDraws draws;
   private final TextValues texts;

   FormatGenerators(Seed seed, ValueLanguage language, DrawSource source) {
      this.draws = new FieldDraws(seed, source);
      this.texts = new TextValues(language);
   }

   @Override
   public ValueRank rank() {
      return ValueRank.GENERATORS;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      Draws fieldDraws = draws.of(ALGORITHM, field);
      SchemaSpec schema = field.schema();
      Optional<String> text = schema.isText() ? texts.valueOf(field, fieldDraws) : Optional.empty();
      return text.map(JsonText::quoted).or(() -> bounded(schema, fieldDraws))
            .map(json -> new ResolvedValue(new ExampleValue(json), ORIGIN));
   }

   /**
    * A number within a range that declares its maximum; a number without maximum
    * is only guessed, by {@link GuessedNumbers}, after the AI.
    */
   private static Optional<String> bounded(SchemaSpec schema, Draws fieldDraws) {
      return schema.range().maximum().flatMap(maximum -> NumberValues.within(schema, fieldDraws));
   }
}
