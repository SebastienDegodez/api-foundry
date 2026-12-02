package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What a contract declares about a field's values beyond its type: its numeric
 * range and its pattern.
 */
public record SchemaConstraints(NumericRange range, Optional<String> pattern) {
   public static SchemaConstraints none() {
      return new SchemaConstraints(NumericRange.none(), Optional.empty());
   }
}
