package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/**
 * The reason a person gives for a decision, as they wrote it; empty when they
 * give none (E1.13).
 */
public record DecisionReason(String text) {
   public DecisionReason {
      Objects.requireNonNull(text, "text");
   }

   /** No reason given. */
   public static DecisionReason none() {
      return new DecisionReason("");
   }
}
