package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What a contract declares about a field's values: its numeric range, its
 * length range and its pattern.
 */
public record SchemaConstraints(NumericRange range, LengthRange length, Optional<String> pattern) {
   public static SchemaConstraints none() {
      return new SchemaConstraints(NumericRange.none(), LengthRange.none(), Optional.empty());
   }
}
