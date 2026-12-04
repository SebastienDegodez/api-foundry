package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of the cancellation of an automatic acceptance on an item the team
 * rule did not accept, or whose acceptance is already cancelled (E4.3).
 */
public final class AutomaticAcceptanceNotFound extends RuntimeException {
   private final ReviewItemKey key;

   public AutomaticAcceptanceNotFound(ReviewItemKey key) {
      super("AutomaticAcceptanceNotFound");
      this.key = key;
   }

   public ReviewItemKey key() {
      return key;
   }
}
