package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Rank 4 of PRD §9, the memory a team promoted by pull request into
 * {@code .foundry/memory/} (E4.2): for a field no earlier rank resolved, the
 * first memory file, in file-name order, that targets it and holds a value of
 * its type answers, origin {@code memory <file>}. The value is drawn with draws
 * keyed by the team's seed, the file and the field, from the {@link DrawSource}
 * port: the same files and seed give the same value (§11 Reproductibilité).
 * Only the files of the repository count; what Foundry learned but nobody
 * promoted never does.
 */
public final class PromotedMemory implements ValueSource {
   private final FieldDraws draws;
   private final List<MemoryFile> files;

   /** The team's memory files, drawing from the source keyed by its seed. */
   public PromotedMemory(Seed seed, List<MemoryFile> files, DrawSource source) {
      this.draws = new FieldDraws(seed, source);
      this.files = List.copyOf(files);
   }

   @Override
   public ValueRank rank() {
      return ValueRank.MEMORY;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      return files.stream().filter(file -> file.targets(field))
            .flatMap(file -> file.valueFor(field, draws.of(file.source(), field)).stream()).findFirst();
   }

   /**
    * Every value of the files that target the field, for a path parameter that
    * needs another value than the first (PRD §5).
    */
   @Override
   public Stream<ResolvedValue> alternativesOf(ValueField field) {
      return files.stream().filter(file -> file.targets(field))
            .flatMap(file -> file.valuesFor(field, draws.of(file.source(), field)));
   }
}
