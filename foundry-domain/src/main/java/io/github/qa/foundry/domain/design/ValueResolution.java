package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;
import java.util.Optional;

/**
 * The value resolution of PRD §9 for one generation (E1.8): the examples mode
 * and one source per available rank, asked in rank order; the first value wins,
 * with its origin. Ranks 2, 3, 4 and 6 come with their stories, each as one
 * more source ({@link #with}); the number {@code generators.format} only
 * guesses (no maximum) is asked after rank 6 ({@link GuessedNumbers}). Within
 * one design, each example of an operation takes its own path parameters
 * ({@link #renewed}).
 */
public final class ValueResolution {
   private final ExamplesMode mode;
   private final ValueChain chain;

   private ValueResolution(ExamplesMode mode, ValueChain chain) {
      this.mode = mode;
      this.chain = chain;
   }

   /**
    * The contract (rank 1) and {@code generators.format} v1 drawing, keyed by the
    * team's seed, from the source of draws (rank 5), in this mode and language.
    */
   public static ValueResolution of(Seed seed, ExamplesMode mode, ValueLanguage language, DrawSource draws) {
      return new ValueResolution(mode, ValueChain.of(List.of(new ContractValues(),
            new FormatGenerators(seed, language, draws), new GuessedNumbers(seed, draws))));
   }

   /** The same resolution with one more source, placed by its rank. */
   public ValueResolution with(ValueSource source) {
      return new ValueResolution(mode, chain.with(source));
   }

   /**
    * The same resolution for a new design: each example of an operation takes its
    * own path parameters, the key Microcks dispatches on (PRD §5).
    */
   ValueResolution renewed() {
      return new ValueResolution(mode, chain.renewed());
   }

   /**
    * The same resolution for a trial design: the path parameter values it takes
    * are its own until {@link #adopt} keeps them, so a design not kept takes none.
    */
   ValueResolution trial() {
      return new ValueResolution(mode, chain.trial());
   }

   /** Keeps the path parameter values the trial design took. */
   void adopt(ValueResolution trial) {
      chain.adopt(trial.chain);
   }

   Optional<ResolvedValue> resolve(ValueField field) {
      return chain.resolve(field);
   }

   /**
    * The value a technique set on a field, taken from the other examples of its
    * operation when the field is a path parameter (PRD §5).
    */
   void take(ValueField field, ExampleValue value) {
      chain.take(field, value);
   }

   boolean requiredOnly() {
      return mode == ExamplesMode.REQUIRED_ONLY;
   }
}
