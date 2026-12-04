package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * The team's dictionaries, in name order, as {@code path.naming v1} reads them
 * (E2.8).
 */
public final class NamingDictionaries {
   private final List<NamingDictionary> dictionaries;

   public NamingDictionaries(List<NamingDictionary> dictionaries) {
      this.dictionaries = List.copyOf(dictionaries);
   }

   /**
    * The parameter named by the first dictionary that holds one of these values.
    */
   Optional<NamedSegment> nameOf(List<PathSegment> values) {
      return dictionaries.stream().flatMap(dictionary -> dictionary.nameOf(values).stream()).findFirst();
   }
}
