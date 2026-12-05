package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * A team dictionary as {@code path.naming v2} reads it: its name
 * ({@code customers.csv}) and its field and values (E1.1, E2.8).
 */
public record NamingDictionary(String name, DictionaryEntries entries) {
   /**
    * The parameter named after its field, when one of the values a place of the
    * path took is one of its values, and its field is a valid, telling name.
    */
   Optional<NamedSegment> nameOf(List<PathSegment> values) {
      return Optional.of(entries.field()).filter(ParameterName::valid).map(ParameterName::new)
            .filter(field -> !field.generic()).filter(field -> holdsAnyOf(values))
            .map(field -> new NamedSegment(field, NamingOrigin.dictionary(name)));
   }

   private boolean holdsAnyOf(List<PathSegment> values) {
      return values.stream().map(PathSegment::decoded).anyMatch(entries.values()::contains);
   }
}
