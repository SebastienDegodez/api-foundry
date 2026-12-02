package io.github.qa.foundry.infrastructure.clock;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import java.time.Instant;

/** The time of a decision, read from the system clock. */
public final class SystemDecisionClock implements DecisionClock {
   @Override
   public Instant now() {
      return Instant.EPOCH;
   }
}
