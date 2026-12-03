package io.github.qa.foundry.infrastructure.clock;

import io.github.qa.foundry.application.traffic.port.TrafficClock;
import java.time.Instant;

/** The system clock, for the moment a reception arrives. */
public final class SystemTrafficClock implements TrafficClock {
   @Override
   public Instant now() {
      return Instant.now();
   }
}
