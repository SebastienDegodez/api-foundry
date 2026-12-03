package io.github.qa.foundry.application.traffic.port;

import java.time.Instant;

/** The moment a reception arrives, and the moment a retention is applied. */
public interface TrafficClock {
   Instant now();
}
