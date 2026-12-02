package io.github.qa.foundry.infrastructure.clock;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import java.time.Clock;
import java.time.Instant;

/** The time of a decision, read from the system clock in UTC (E1.13). */
public final class SystemDecisionClock implements DecisionClock {
   private final Clock clock = Clock.systemUTC();

   @Override
   public Instant now() {
      return clock.instant();
   }
}
