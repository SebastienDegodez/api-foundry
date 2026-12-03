package io.github.qa.foundry.infrastructure.clock;

import io.github.qa.foundry.application.contract.port.AuditClock;
import java.time.Instant;

/** The system clock, for the time of an audit (E1.9). */
public final class SystemAuditClock implements AuditClock {
   @Override
   public Instant now() {
      return Instant.now();
   }
}
