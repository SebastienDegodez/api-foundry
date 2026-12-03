package io.github.qa.foundry.domain.contract;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * The parameter and property names of a contract, in contract order (E1.9).
 */
public record PropertyNames(List<PropertyName> values) {
   public PropertyNames {
      values = List.copyOf(values);
   }

   /**
    * The groups of names that read the same words with several spellings, in the
    * order of their first use; each spelling at its first use.
    */
   public List<NamingConflict> conflicts() {
      return firstUses().stream()
            .collect(Collectors.groupingBy(PropertyName::words, LinkedHashMap::new, Collectors.toList())).values()
            .stream().filter(spellings -> spellings.size() > 1).map(NamingConflict::new).toList();
   }

   /** Each spelling at its first use, in contract order. */
   public List<PropertyName> firstUses() {
      return List.copyOf(values.stream().collect(
            Collectors.toMap(PropertyName::spelling, Function.identity(), (first, later) -> first, LinkedHashMap::new))
            .values());
   }
}
