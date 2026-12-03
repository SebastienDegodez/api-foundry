package io.github.qa.foundry.domain.traffic;

import java.time.Instant;

/**
 * One reception kept in a team space's exchange log: when it arrived and what
 * it gave (E2.7, §11 Données).
 */
public record ReceivedTraffic(Instant receivedAt, Reception reception) {
   /** Whether it is still kept when the oldest kept reception is that one. */
   boolean keptSince(Instant oldest) {
      return !receivedAt.isBefore(oldest);
   }
}
