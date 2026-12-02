package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The declared minLength and maxLength of a string, each optional. */
public record LengthRange(Optional<Integer> minimum, Optional<Integer> maximum) {
   public static LengthRange none() {
      return new LengthRange(Optional.empty(), Optional.empty());
   }
}
