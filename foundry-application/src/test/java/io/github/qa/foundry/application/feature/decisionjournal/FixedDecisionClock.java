package io.github.qa.foundry.application.feature.decisionjournal;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import java.time.Instant;

/** The clock of the acceptance tests (fake by policy): the time a step sets. */
public final class FixedDecisionClock implements DecisionClock {
   private Instant now = Instant.parse("2026-11-16T09:00:00Z");

   public void set(Instant time) {
      now = time;
   }

   @Override
   public Instant now() {
      return now;
   }
}
