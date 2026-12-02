package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * Rank 3 of PRD §9, the team's dictionaries (E1.1, E1.8): for a field, the
 * first dictionary, in file-name order, that targets it and holds a value of
 * its type answers, origin {@code dictionary <file>}. The value is drawn with
 * draws keyed by the team's seed, the dictionary and the field: the same
 * contract, dictionary and seed give the same value (E1.7). The draws come from
 * the {@link DrawSource} port, never from a platform random. Also tells which
 * dictionaries target a field the contract does not have.
 */
public final class TeamDictionaries implements ValueSource {
   private final FieldDraws draws;
   private final List<ValueDictionary> dictionaries;

   /**
    * The team's dictionaries, drawing from the source of draws keyed by the team's
    * seed.
    */
   public TeamDictionaries(Seed seed, List<ValueDictionary> dictionaries, DrawSource source) {
      this.draws = new FieldDraws(seed, source);
      this.dictionaries = List.copyOf(dictionaries);
   }

   @Override
   public ValueRank rank() {
      return ValueRank.DICTIONARY;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      return dictionaries.stream().filter(dictionary -> dictionary.targets(field))
            .flatMap(dictionary -> dictionary.valueFor(field, draws.of(dictionary.source(), field)).stream())
            .findFirst();
   }

   /**
    * Every value of the dictionaries that target the field, each dictionary in the
    * order its draws give, for a path parameter that needs another value than the
    * first (PRD §5).
    */
   @Override
   public Stream<ResolvedValue> alternativesOf(ValueField field) {
      return dictionaries.stream().filter(dictionary -> dictionary.targets(field))
            .flatMap(dictionary -> dictionary.valuesFor(field, draws.of(dictionary.source(), field)));
   }

   /** The dictionaries whose targeted field the contract does not have. */
   public List<UnusedDictionary> unusedIn(RestContract contract) {
      Set<String> fields = contract.fieldNames().map(ValueField::normalized).collect(Collectors.toSet());
      return dictionaries.stream().filter(dictionary -> !dictionary.targetsAnyOf(fields))
            .map(dictionary -> new UnusedDictionary(dictionary.file(), dictionary.field())).toList();
   }
}
