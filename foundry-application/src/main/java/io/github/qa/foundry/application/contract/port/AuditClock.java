package io.github.qa.foundry.application.contract.port;

import java.time.Instant;

/** Gateway: « What time is it? », for the time of an audit (E1.9). */
@FunctionalInterface
public interface AuditClock {
   Instant now();
}
