package io.github.qa.foundry.application.proposal.port;

import java.time.Instant;

/** Tells the time of a decision (E1.13): the domain reads no clock. */
@FunctionalInterface
public interface DecisionClock {
   Instant now();
}
