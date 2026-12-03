package io.github.qa.foundry.application.design.port;

import java.time.Instant;

/** The moment a person decides on a path pattern (E2.12, §11 Audit). */
@FunctionalInterface
public interface PathDecisionClock {
   Instant now();
}
