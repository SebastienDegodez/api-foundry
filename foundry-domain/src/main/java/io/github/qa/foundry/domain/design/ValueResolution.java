package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The value resolution of PRD §9 for one generation (E1.8): the examples mode
 * and one source per available rank, asked in rank order; the first value wins,
 * with its origin. Ranks 2, 3, 4 and 6 come with their stories, each as one
 * more source ({@link #with}).
 */
public final class ValueResolution {
   private final ExamplesMode mode;
   private final List<ValueSource> sources;

   private ValueResolution(ExamplesMode mode, List<ValueSource> sources) {
      this.mode = mode;
      this.sources = sources.stream().sorted(Comparator.comparing(ValueSource::rank)).toList();
   }

   /**
    * The contract (rank 1) and {@code generators.format} v1 drawing, keyed by the
    * team's seed, from the source of draws (rank 5), in this mode and language.
    */
   public static ValueResolution of(Seed seed, ExamplesMode mode, ValueLanguage language, DrawSource draws) {
      return new ValueResolution(mode, List.of(new ContractValues(), new FormatGenerators(seed, language, draws)));
   }

   /** The same resolution with one more source, placed by its rank. */
   public ValueResolution with(ValueSource source) {
      return new ValueResolution(mode, Stream.concat(sources.stream(), Stream.of(source)).toList());
   }

   Optional<ResolvedValue> resolve(ValueField field) {
      return sources.stream().flatMap(source -> source.valueOf(field).stream()).findFirst();
   }

   boolean requiredOnly() {
      return mode == ExamplesMode.REQUIRED_ONLY;
   }
}
