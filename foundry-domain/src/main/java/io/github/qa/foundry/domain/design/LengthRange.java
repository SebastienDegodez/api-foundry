package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/** The declared minLength and maxLength of a string, each optional. */
public record LengthRange(Optional<Integer> minimum, Optional<Integer> maximum) {
   public static LengthRange none() {
      return new LengthRange(Optional.empty(), Optional.empty());
   }

   /**
    * Strings of each declared length (valid) and of one character more outside it
    * (invalid); none shorter than nothing.
    */
   List<DesignedValue> boundaryValues() {
      return Stream
            .concat(minimum.stream().flatMap(LengthRange::aroundMinimum),
                  maximum.stream().flatMap(length -> Stream.of(ofLength(length, true), ofLength(length + 1, false))))
            .toList();
   }

   /** Whether a text of that length is within the range. */
   boolean admits(int length) {
      return minimum.map(least -> length >= least).orElse(true) && maximum.map(most -> length <= most).orElse(true);
   }

   private static Stream<DesignedValue> aroundMinimum(int length) {
      Stream<DesignedValue> shortest = Stream.of(ofLength(length, true));
      return length > 0 ? Stream.concat(shortest, Stream.of(ofLength(length - 1, false))) : shortest;
   }

   private static DesignedValue ofLength(int length, boolean valid) {
      return new DesignedValue("length " + length, ExampleValue.ofText("a".repeat(length)), valid);
   }
}
