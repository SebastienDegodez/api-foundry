package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/** The declared minimum and maximum of a number, each optional. */
public record NumericRange(Optional<NumericBound> minimum, Optional<NumericBound> maximum) {
   public static NumericRange none() {
      return new NumericRange(Optional.empty(), Optional.empty());
   }

   /** Each declared bound's boundary values, the minimum's first. */
   List<DesignedValue> boundaryValues() {
      return Stream.concat(minimum.stream().flatMap(bound -> bound.asMinimum().stream()),
            maximum.stream().flatMap(bound -> bound.asMaximum().stream())).toList();
   }
}
