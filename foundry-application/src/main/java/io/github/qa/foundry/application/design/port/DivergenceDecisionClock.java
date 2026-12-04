package io.github.qa.foundry.application.design.port;

import java.time.Instant;

/** Gateway: « What time is it? », for the stamp of a divergence decision. */
@FunctionalInterface
public interface DivergenceDecisionClock {
   Instant now();
}
