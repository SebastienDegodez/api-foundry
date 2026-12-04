package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The other sequences of a journey, most sessions first, then the first
 * observed.
 */
public record JourneyVariants(List<ObservedSequence> variants) {
   public JourneyVariants {
      variants = List.copyOf(variants);
   }
}
