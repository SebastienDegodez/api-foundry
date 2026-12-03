package io.github.qa.foundry.domain.traffic;

/**
 * A team token that cannot designate a team space: shorter than 16 characters
 * or holding a space (E2.7).
 */
public final class TrafficTokenInvalid extends IllegalArgumentException {
   public TrafficTokenInvalid() {
      super("A team token holds at least 16 characters and no space");
   }
}
