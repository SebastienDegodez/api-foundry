package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * Rank 3 of PRD §9, the team's dictionaries (E1.1, E1.8): for a field, the
 * first dictionary, in file-name order, that targets it and holds a value of
 * its type answers, origin {@code dictionary <file>}. The value is drawn from a
 * random derived from the team's seed, the dictionary and the field: the same
 * contract, dictionary and seed give the same value (E1.7). Also tells which
 * dictionaries target a field the contract does not have.
 */
public final class TeamDictionaries implements ValueSource {
   private final Seed seed;
   private final List<ValueDictionary> dictionaries;

   public TeamDictionaries(Seed seed, List<ValueDictionary> dictionaries) {
      this.seed = seed;
      this.dictionaries = List.copyOf(dictionaries);
   }

   @Override
   public ValueRank rank() {
      return ValueRank.DICTIONARY;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      return dictionaries.stream().filter(dictionary -> dictionary.targets(field))
            .flatMap(
                  dictionary -> dictionary.valueFor(field, FieldRandom.of(seed, dictionary.source(), field)).stream())
            .findFirst();
   }

   /** The dictionaries whose targeted field the contract does not have. */
   public List<UnusedDictionary> unusedIn(RestContract contract) {
      Set<String> fields = contract.fieldNames().map(ValueField::normalized).collect(Collectors.toSet());
      return dictionaries.stream().filter(dictionary -> !dictionary.targetsAnyOf(fields))
            .map(dictionary -> new UnusedDictionary(dictionary.file(), dictionary.field())).toList();
   }
}
